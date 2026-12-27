using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tenants;
using Studio.Infrastructure.Persistence.Options;
using Studio.Shared.Tenancy;
using System.Data.Common;

namespace Studio.Infrastructure.Persistence.Readers;

/// <summary>
/// Dapper-backed, memory-cached tenant lookup. Stateless apart from the shared <see cref="IMemoryCache"/>,
/// so it is safe as a singleton and can be consumed by middleware and the CORS policy provider.
/// </summary>
internal sealed class TenantDirectory(
    ISqlConnectionFactory connectionFactory,
    IMemoryCache cache,
    IOptions<TenancyCacheOptions> cacheOptions,
    IOptions<TenantUrlOptions> urlOptions,
    ILogger<TenantDirectory> logger) : ITenantDirectory
{
    private const string OriginHostsCacheKey = "tenant:origin-hosts";

    private const string ByApiKeySql = """
        SELECT Id AS TenantId, BusinessName AS TenantName, DomainName AS Domain
        FROM base.Tenant
        WHERE ApiKey = @Identifier AND Active = 1
        """;

    private const string ByDomainSql = """
        SELECT Id AS TenantId, BusinessName AS TenantName, DomainName AS Domain
        FROM base.Tenant
        -- DomainName may be stored bare (panel.example.ir) or with an explicit scheme (http://localhost:57706).
        WHERE DomainName IN (@Identifier, 'http://' + @Identifier, 'https://' + @Identifier) AND Active = 1
        """;

    private const string SettingSql = "SELECT [Value] FROM base.setting WHERE [TenantId] = @TenantId AND [key] = @Key";

    private const string SiteMapCacheKey = "tenant:site-map";

    private const string WebsitesSql = "SELECT Id AS TenantId, BusinessName AS TenantName, DomainName AS Domain, BookingUrl FROM base.Tenant WHERE Active = 1";

    private const string OriginsSql = "SELECT DomainName, WebsiteUrl, BookingUrl FROM base.Tenant WHERE Active = 1";

    public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken cancellationToken)
        => FindCachedAsync($"tenant:key:{apiKey}", ByApiKeySql, apiKey, cancellationToken);

    public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken cancellationToken)
        => FindCachedAsync($"tenant:domain:{domain}", ByDomainSql, domain, cancellationToken);

    public async Task<TenantContext?> FindActiveByWebsiteAsync(string host, CancellationToken cancellationToken)
    {
        var key = WebsiteHost.Normalize(host);
        if (key is null)
            return null;

        var map = await GetSiteMapAsync(cancellationToken);
        return map.GetValueOrDefault(key);
    }

    /// <summary>
    /// Canonical website host → tenant, built once and cached whole (so unknown origins cannot grow the cache). An address
    /// that two active tenants share maps to <c>null</c>: nobody is served rather than the wrong studio.
    /// </summary>
    private async Task<IReadOnlyDictionary<string, TenantContext?>> GetSiteMapAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(SiteMapCacheKey, out IReadOnlyDictionary<string, TenantContext?>? cached) && cached is not null)
            return cached;

        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = (await connection.QueryAsync<SiteRow>(new CommandDefinition(WebsitesSql, cancellationToken: cancellationToken))).ToList();

        var owners = TenantAddressRules.BookingOwners(rows.Select(r => new TenantAddressRules.Row(r.TenantId, r.Domain ?? string.Empty, r.BookingUrl ?? string.Empty)));
        foreach (var (host, owner) in owners.Where(o => o.Value is null))
            logger.LogWarning("Website address {Host} is shared by several active tenants; the booking site is unavailable for it", host);

        // One query for the two settings of every owning studio (not two per studio).
        var ownerIds = owners.Values.OfType<int>().ToList();
        var settings = ownerIds.Count == 0
            ? []
            : (await connection.QueryAsync<(int TenantId, string Key, string Value)>(new CommandDefinition(
                "SELECT [TenantId], [key] AS [Key], [Value] FROM base.setting WHERE [TenantId] IN @Ids AND [key] IN ('EnamadId', 'EnamadCode')",
                new { Ids = ownerIds }, cancellationToken: cancellationToken))).ToList();

        var map = new Dictionary<string, TenantContext?>(StringComparer.OrdinalIgnoreCase);
        foreach (var (host, owner) in owners)
        {
            if (owner is not { } id)
            {
                map[host] = null;
                continue;
            }

            var row = rows.First(r => r.TenantId == id);
            map[host] = new TenantContext
            {
                TenantId = id,
                TenantName = row.TenantName ?? string.Empty,
                EnamadId = settings.FirstOrDefault(s => s.TenantId == id && s.Key == "EnamadId").Value,
                EnamadCode = settings.FirstOrDefault(s => s.TenantId == id && s.Key == "EnamadCode").Value,
                Domain = TenantOrigin.Normalize(row.Domain, urlOptions.Value.DefaultScheme) ?? string.Empty
            };
        }

        cache.Set(SiteMapCacheKey, (IReadOnlyDictionary<string, TenantContext?>)map, cacheOptions.Value.Duration);
        return map;
    }

    private sealed record SiteRow(int TenantId, string? TenantName, string? Domain, string? BookingUrl);

    public async Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(OriginHostsCacheKey, out IReadOnlySet<string>? cached) && cached is not null)
            return cached;

        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<(string? DomainName, string? WebsiteUrl, string? BookingUrl)>(
            new CommandDefinition(OriginsSql, cancellationToken: cancellationToken));

        var hosts = rows
            .SelectMany(r => new[] { OriginHost.Normalize(r.DomainName), WebsiteHost.Normalize(r.WebsiteUrl), WebsiteHost.Normalize(r.BookingUrl) })
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        cache.Set(OriginHostsCacheKey, (IReadOnlySet<string>)hosts, cacheOptions.Value.Duration);
        return hosts;
    }

    public void Evict(string apiKey, params string[] domainNames)
    {
        cache.Remove(OriginHostsCacheKey);
        cache.Remove(SiteMapCacheKey);
        cache.Remove($"tenant:key:{apiKey}");
        foreach (var host in domainNames.Select(OriginHost.Normalize).OfType<string>())
            cache.Remove($"tenant:domain:{host}");
    }

    private async Task<TenantContext?> FindCachedAsync(string cacheKey, string sql, string identifier, CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(cacheKey, out TenantContext? cached))
            return cached;

        var tenant = await LoadAsync(sql, identifier, cancellationToken);

        var options = cacheOptions.Value;
        cache.Set(cacheKey, tenant, tenant is null ? options.NotFoundDuration : options.Duration);
        return tenant;
    }

    private async Task<TenantContext?> LoadAsync(string sql, string identifier, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var tenant = await connection.QueryFirstOrDefaultAsync<TenantContext>(
            new CommandDefinition(sql, new { Identifier = identifier }, cancellationToken: cancellationToken));
        if (tenant is null)
            return null;

        tenant.EnamadId = await GetSettingAsync(connection, tenant.TenantId, "EnamadId", cancellationToken);
        tenant.EnamadCode = await GetSettingAsync(connection, tenant.TenantId, "EnamadCode", cancellationToken);

        // Absolute origin (scheme://host[:port]); explicit schemes in the stored value win over the default.
        tenant.Domain = TenantOrigin.Normalize(tenant.Domain, urlOptions.Value.DefaultScheme) ?? string.Empty;

        return tenant;
    }

    private static Task<string?> GetSettingAsync(DbConnection connection, int tenantId, string key, CancellationToken cancellationToken)
        => connection.QueryFirstOrDefaultAsync<string?>(
            new CommandDefinition(SettingSql, new { TenantId = tenantId, Key = key }, cancellationToken: cancellationToken));
}
