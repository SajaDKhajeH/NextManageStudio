using Dapper;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Persistence.Options;
using Studio.Infrastructure.Persistence.Readers;
using System.Data.Common;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The website lookup against a real SQL Server (opt-in, <c>STUDIO_INTEGRATION_DB</c>, all migrations applied): the SQL, the
/// canonical comparison, the fail-closed duplicate and the cache drop. The studios it inserts are removed afterwards.
/// </summary>
public class TenantDirectoryWebsiteIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Factory(string cs) : ISqlConnectionFactory
    {
        public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken ct)
        {
            var connection = new SqlConnection(cs);
            await connection.OpenAsync(ct);
            return connection;
        }
    }

    [Fact]
    public async Task Websites_are_found_by_canonical_address_and_a_shared_address_serves_nobody()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var tag = Guid.NewGuid().ToString("N")[..10];
        var unique = $"u{tag}.test"; var shared = $"s{tag}.test"; var none = $"n{tag}.test";
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        var ids = new List<int>();
        async Task<int> Insert(string key, string domain, string website, bool active)
        {
            var id = await connection.ExecuteScalarAsync<int>(
                "INSERT INTO base.Tenant (ApiKey,FullName,Mobile,WebsiteUrl,BookingUrl,DomainName,BusinessName,Active,Address) OUTPUT inserted.Id VALUES (@k,N'x','0912',@o,@w,@d,N'x',@a,'')",
                new { k = key + tag, o = $"own-{domain}", w = website, d = domain, a = active });
            ids.Add(id);
            return id;
        }

        try
        {
            var one = await Insert("1", $"p1{tag}.test", $"https://www.{unique.ToUpperInvariant()}/", true);
            await Insert("2", $"p2{tag}.test", shared, true);
            await Insert("3", $"p3{tag}.test", $"HTTP://{shared}", true);
            await Insert("4", $"p4{tag}.test", "-", true);
            await Insert("5", $"p5{tag}.test", none, false); // inactive: not served

            var cache = new MemoryCache(new MemoryCacheOptions());
            var directory = new TenantDirectory(new Factory(ConnectionString), cache,
                Options.Create(new TenancyCacheOptions()), Options.Create(new TenantUrlOptions()), NullLogger<TenantDirectory>.Instance);

            Assert.Equal(one, (await directory.FindActiveByWebsiteAsync(unique, default))?.TenantId);
            Assert.Equal(one, (await directory.FindActiveByWebsiteAsync($"WWW.{unique}", default))?.TenantId);
            Assert.Null(await directory.FindActiveByWebsiteAsync(shared, default));
            Assert.Null(await directory.FindActiveByWebsiteAsync(none, default));
            Assert.Null(await directory.FindActiveByWebsiteAsync("-", default));
            Assert.Null(await directory.FindActiveByWebsiteAsync($"p1{tag}.test", default)); // the panel domain is not a website
            Assert.Null(await directory.FindActiveByWebsiteAsync($"own-p1{tag}.test", default)); // neither is the studio's own site

            var origins = await directory.GetActiveOriginHostsAsync(default);
            Assert.Contains(unique, origins);
            Assert.Contains($"own-p1{tag}.test", origins); // may keep calling the public API from its pages
            Assert.DoesNotContain("-", origins);

            // Editing one of the sharing studios and evicting makes the other one reachable at once.
            await connection.ExecuteAsync("UPDATE base.Tenant SET BookingUrl = 'moved' + @t + '.test' WHERE ApiKey = '3' + @t", new { t = tag });
            Assert.Null(await directory.FindActiveByWebsiteAsync(shared, default)); // still cached
            directory.Evict("3" + tag);
            Assert.NotNull(await directory.FindActiveByWebsiteAsync(shared, default));
        }
        finally
        {
            if (ids.Count > 0)
            {
                await connection.ExecuteAsync("DELETE FROM base.Tenant WHERE Id IN @ids", new { ids });
            }
        }
    }
}
