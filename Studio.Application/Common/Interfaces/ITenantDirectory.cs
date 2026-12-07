#nullable enable
using Studio.Shared.Tenancy;

namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Read-only lookup of active tenants, used by request-pipeline concerns (tenant resolution, CORS).
/// Implementations are expected to cache results.
/// </summary>
public interface ITenantDirectory
{
    /// <summary>Finds an active tenant by its API key, or <c>null</c>.</summary>
    Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken cancellationToken);

    /// <summary>Finds an active tenant by its registered domain name, or <c>null</c>.</summary>
    Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken cancellationToken);

    /// <summary>
    /// Normalized hosts (lower-case, no scheme, no leading <c>www.</c>, optional <c>:port</c>)
    /// of all active tenants' domain names and website URLs. Used to build the CORS allow-list.
    /// </summary>
    Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken cancellationToken);

    /// <summary>Drops the cached lookups of an edited tenant (its API key and old and new domain names).</summary>
    void Evict(string apiKey, params string[] domainNames);
}
