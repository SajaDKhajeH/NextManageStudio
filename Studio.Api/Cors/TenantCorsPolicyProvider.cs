using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using Studio.Api.Middlewares;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.Api.Cors;

/// <summary>
/// Runtime CORS policy: an origin is allowed when its host matches an active tenant's domain/website
/// (via the cached <see cref="ITenantDirectory"/>) or a configured <see cref="TenantCorsOptions.AdditionalOrigins"/> entry.
/// Replaces the former startup-time snapshot, so tenant changes apply without a restart.
/// </summary>
internal sealed class TenantCorsPolicyProvider(
    ITenantDirectory tenantDirectory,
    IOptions<TenantCorsOptions> options,
    ILogger<TenantCorsPolicyProvider> logger) : ICorsPolicyProvider
{
    public const string PolicyName = "TenantCORS";

    private static readonly CorsPolicy DenyAll = new CorsPolicyBuilder().Build();

    private readonly HashSet<string> _additionalHosts = options.Value.AdditionalOrigins
        .Select(OriginHost.Normalize)
        .OfType<string>()
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    public async Task<CorsPolicy?> GetPolicyAsync(HttpContext context, string? policyName)
    {
        if (policyName is not null && !string.Equals(policyName, PolicyName, StringComparison.Ordinal))
            return null;

        var origin = context.Request.Headers.Origin.ToString();
        if (!Uri.TryCreate(origin, UriKind.Absolute, out var originUri)
            || (originUri.Scheme != Uri.UriSchemeHttp && originUri.Scheme != Uri.UriSchemeHttps))
        {
            return DenyAll;
        }

        var host = OriginHost.Normalize(origin);
        if (host is null)
            return DenyAll;

        var allowed = _additionalHosts.Contains(host)
            || (await tenantDirectory.GetActiveOriginHostsAsync(context.RequestAborted)).Contains(host);

        if (!allowed)
        {
            logger.LogInformation("CORS origin {Origin} rejected: not a registered tenant origin.", origin);
            return DenyAll;
        }

        return new CorsPolicyBuilder()
            .WithOrigins(origin)
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders(TraceIdHeaderMiddleware.HeaderName)
            .AllowCredentials()
            .SetPreflightMaxAge(options.Value.PreflightMaxAge)
            .Build();
    }
}
