using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Api.Cors;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Tenancy;

public class TenantCorsPolicyProviderTests
{
    private sealed class FakeDirectory(params string[] hosts) : ITenantDirectory
    {
        public Task<TenantContext?> FindActiveByWebsiteAsync(string host, CancellationToken ct) => Task.FromResult<TenantContext?>(null);
        public void Evict(string apiKey, params string[] domainNames) { }

        public int OriginLookups { get; private set; }
        public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken ct) => Task.FromResult<TenantContext?>(null);
        public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken ct) => Task.FromResult<TenantContext?>(null);
        public Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken ct)
        {
            OriginLookups++;
            return Task.FromResult<IReadOnlySet<string>>(new HashSet<string>(hosts, StringComparer.OrdinalIgnoreCase));
        }
    }

    private static TenantCorsPolicyProvider Create(ITenantDirectory directory, params string[] additional)
        => new(directory,
            Microsoft.Extensions.Options.Options.Create(new TenantCorsOptions { AdditionalOrigins = additional }),
            NullLogger<TenantCorsPolicyProvider>.Instance);

    private static HttpContext Request(string origin)
    {
        var ctx = new DefaultHttpContext();
        ctx.Request.Headers.Origin = origin;
        return ctx;
    }

    [Theory]
    [InlineData("https://panel.studio.ir")]
    [InlineData("http://www.panel.studio.ir")]
    public async Task Allows_registered_tenant_origin_and_echoes_it(string origin)
    {
        var policy = (await Create(new FakeDirectory("panel.studio.ir")).GetPolicyAsync(Request(origin), TenantCorsPolicyProvider.PolicyName))!;

        Assert.Equal([origin], policy.Origins);
        Assert.True(policy.SupportsCredentials);
    }

    [Theory]
    [InlineData("https://evil.example")]
    [InlineData("https://panel.studio.ir.evil.example")]
    [InlineData("ftp://panel.studio.ir")]
    [InlineData("null")]
    public async Task Denies_unknown_or_non_http_origins(string origin)
    {
        var policy = (await Create(new FakeDirectory("panel.studio.ir")).GetPolicyAsync(Request(origin), TenantCorsPolicyProvider.PolicyName))!;

        Assert.Empty(policy.Origins);
    }

    [Fact]
    public async Task Additional_origins_are_allowed_without_a_database_lookup()
    {
        var directory = new FakeDirectory();
        var policy = (await Create(directory, "http://localhost:57706").GetPolicyAsync(Request("http://localhost:57706"), null))!;

        Assert.Equal(["http://localhost:57706"], policy.Origins);
        Assert.Equal(0, directory.OriginLookups);
    }

    [Fact]
    public async Task Ignores_other_policy_names()
        => Assert.Null(await Create(new FakeDirectory()).GetPolicyAsync(Request("https://a.b"), "Other"));
}
