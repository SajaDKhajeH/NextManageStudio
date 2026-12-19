using Microsoft.AspNetCore.Http;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Tenancy;

public class TenantService(IHttpContextAccessor httpContextAccessor) : ICurrentTenantService
{
    // Work that runs without an HTTP request (a background job) states its studio here. The value flows with the async call chain
    // only, so it can never leak into another request or another job.
    private static readonly AsyncLocal<TenantContext?> Ambient = new();

    public TenantContext? CurrentTenant => Ambient.Value
        ?? httpContextAccessor.HttpContext?.Items[Middlewares.TenantValidationMiddleware.TenantContextItemKey] as TenantContext;

    /// <summary>Makes <paramref name="tenant"/> the current studio until the returned scope is disposed (background jobs only).</summary>
    public static IDisposable RunAs(TenantContext tenant)
    {
        var previous = Ambient.Value;
        Ambient.Value = tenant;
        return new Restore(previous);
    }

    private sealed class Restore(TenantContext? previous) : IDisposable
    {
        public void Dispose() => Ambient.Value = previous;
    }
}
