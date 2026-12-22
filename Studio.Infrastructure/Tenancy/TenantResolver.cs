using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Studio.Infrastructure.Tenancy;

public static class TenantResolver
{
    public const string ApiKeyHeaderName = "x-api-key";

    /// <summary>Canonical host of the <c>Origin</c> header for the booking website API, or <c>null</c> when absent or unusable.</summary>
    public static string? ResolveSiteHost(HttpContext httpContext)
        => httpContext.Request.Headers.TryGetValue("Origin", out var origins)
            ? Studio.Shared.Tenancy.WebsiteHost.Normalize(origins.FirstOrDefault())
            : null;

    public static TenantResolutionResult? ResolveTenant(HttpContext httpContext, ILogger logger)
    {
        // by api-key
        if (httpContext.Request.Headers.TryGetValue(ApiKeyHeaderName, out var apiKeys) && !string.IsNullOrWhiteSpace(apiKeys.FirstOrDefault()))
        {
            var apiKey = apiKeys.FirstOrDefault()!.Trim();
            return new TenantResolutionResult(TenantResolveType.ApiKey, apiKey);
        }

        //by origin
        if (httpContext.Request.Headers.TryGetValue("Origin", out var origins) && !string.IsNullOrWhiteSpace(origins.FirstOrDefault()))
        {
            var origin = origins.FirstOrDefault()!;
            try
            {
                if (origin.Contains("localhost"))
                {
                    if (origin.Contains(":"))
                    {
                        if (origin.StartsWith("http://"))
                            origin = origin.Replace("http://", "");
                        if (origin.StartsWith("https://"))
                            origin = origin.Replace("https://", "");
                        return new TenantResolutionResult(TenantResolveType.Domain, origin);
                    }
                    httpContext.Request.Headers.TryGetValue("Host", out var h);
                    return new TenantResolutionResult(TenantResolveType.Domain, h);
                }
                var hostName = new Uri(origin).Host;
                if (hostName.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
                    hostName = hostName[4..];

                return new TenantResolutionResult(TenantResolveType.Domain, hostName);
            }
            catch (UriFormatException ex)
            {
                logger.LogWarning(ex, "Invalid Origin URI: {Origin}", origin);
            }
        }

        //optional fallback
        //var requestHost = httpContext.Request.Host.Host;
        //if (!string.IsNullOrEmpty(requestHost))
        //{
        //    if (requestHost.StartsWith("www.", StringComparison.OrdinalIgnoreCase))
        //        requestHost = requestHost[4..];

        //    return new TenantResolutionResult(TenantResolveType.Domain, requestHost);
        //}

        //logger.Fatal("Tenant resolution failed: No ApiKey, Origin, or Host found in request.");
        return null;
    }
}