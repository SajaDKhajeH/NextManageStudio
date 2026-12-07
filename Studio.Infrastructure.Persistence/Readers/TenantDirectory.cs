using Dapper;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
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
    IOptions<TenantUrlOptions> urlOptions) : ITenantDirectory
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

    private const string OriginsSql = "SELECT DomainName, WebsiteUrl FROM base.Tenant WHERE Active = 1";

    public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken cancellationToken)
        => FindCachedAsync($"tenant:key:{apiKey}", ByApiKeySql, apiKey, cancellationToken);

    public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken cancellationToken)
        => FindCachedAsync($"tenant:domain:{domain}", ByDomainSql, domain, cancellationToken);

    public async Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken cancellationToken)
    {
        if (cache.TryGetValue(OriginHostsCacheKey, out IReadOnlySet<string>? cached) && cached is not null)
            return cached;

        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        var rows = await connection.QueryAsync<(string? DomainName, string? WebsiteUrl)>(
            new CommandDefinition(OriginsSql, cancellationToken: cancellationToken));

        var hosts = rows
            .SelectMany(r => new[] { OriginHost.Normalize(r.DomainName), OriginHost.Normalize(r.WebsiteUrl) })
            .OfType<string>()
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        cache.Set(OriginHostsCacheKey, (IReadOnlySet<string>)hosts, cacheOptions.Value.Duration);
        return hosts;
    }

    public void Evict(string apiKey, params string[] domainNames)
    {
        cache.Remove(OriginHostsCacheKey);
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
