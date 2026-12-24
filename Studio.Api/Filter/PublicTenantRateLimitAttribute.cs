using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;
using Studio.Api.Extensions;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Tenancy;
using System.Threading.RateLimiting;

namespace Studio.Api.Filter;

/// <summary>
/// Second stage of the public API limit (SEC-S02): the studio's own budget. It is a filter because the rate-limiter
/// middleware runs before tenant resolution, where the <c>x-api-key</c> is still unverified text.
/// </summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class PublicTenantRateLimitAttribute : Attribute, IAsyncResourceFilter
{
    public async Task OnResourceExecutionAsync(ResourceExecutingContext context, ResourceExecutionDelegate next)
    {
        var http = context.HttpContext;
        var tenant = http.RequestServices.GetRequiredService<ICurrentTenantService>().CurrentTenant;
        if (tenant is not null)
        {
            using var lease = http.RequestServices.GetRequiredService<PublicTenantRateLimiter>().Acquire(
                tenant.TenantId,
                byApiKey: !string.IsNullOrWhiteSpace(http.Request.Headers[TenantResolver.ApiKeyHeaderName]),
                isWrite: !HttpMethods.IsGet(http.Request.Method));
            if (!lease.IsAcquired)
            {
                context.Result = new EmptyResult();
                await RateLimitingExtensions.WriteRejectionAsync(http, lease, http.RequestAborted);
                return;
            }
        }

        await next();
    }
}

/// <summary>
/// The studio budgets (one instance per process). Calls identified only by <c>Origin</c>, which anyone can send, have
/// their own budget: they can never use up the one of the studio's real website, which holds the API key.
/// </summary>
public sealed class PublicTenantRateLimiter(IOptions<PublicApiRateLimitOptions> options) : IDisposable
{
    private readonly PartitionedRateLimiter<(int TenantId, bool ByApiKey)> _all =
        Create(options.Value.TenantPermitLimit, options.Value.WindowSeconds);

    private readonly PartitionedRateLimiter<(int TenantId, bool ByApiKey)> _writes =
        Create(options.Value.TenantWritePermitLimit, options.Value.WindowSeconds);

    public RateLimitLease Acquire(int tenantId, bool byApiKey, bool isWrite)
    {
        var key = (tenantId, byApiKey);
        if (isWrite)
        {
            var write = _writes.AttemptAcquire(key);
            if (!write.IsAcquired)
                return write;
            write.Dispose(); // window limiters give nothing back on dispose
        }
        return _all.AttemptAcquire(key);
    }

    public void Dispose()
    {
        _all.Dispose();
        _writes.Dispose();
    }

    private static PartitionedRateLimiter<(int, bool)> Create(int permitLimit, int windowSeconds)
        => PartitionedRateLimiter.Create<(int, bool), (int, bool)>(key =>
            RateLimitPartition.GetSlidingWindowLimiter(key, _ => RateLimitingExtensions.Window(permitLimit, windowSeconds)));
}
