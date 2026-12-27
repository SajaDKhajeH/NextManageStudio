using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Api.Controllers.Public;
using Studio.Api.Controllers.Site;
using Studio.Api.Extensions;
using Studio.Api.Filter;
using Studio.Api.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities;
using Studio.Infrastructure.Middlewares;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;
using System.Net;
using System.Reflection;

namespace Studio.UnitTests.Security;

/// <summary>SEC-S02 and the booking website limits, over real HTTP with the real tenant-resolution middleware.</summary>
public class PublicRateLimitTests
{
    private const string Read = "/api/public/PublicProbe", Site = "/api/site/probe";

    [Fact]
    public async Task Rotating_the_api_key_does_not_give_a_new_budget()
    {
        await using var host = await Host.StartAsync(new() { ["RateLimiting:PublicApi:AddressPermitLimit"] = "5" });

        for (var i = 0; i < 5; i++)
            Assert.Equal(HttpStatusCode.Forbidden, await host.Status(Read, "1.1.1.1", apiKey: $"random-{i}"));

        Assert.Equal(HttpStatusCode.TooManyRequests, await host.Status(Read, "1.1.1.1", apiKey: "random-new"));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "2.2.2.2", apiKey: "key-1"));
    }

    [Fact]
    public async Task A_studio_keeps_one_budget_across_addresses_and_does_not_use_up_another_studios()
    {
        await using var host = await Host.StartAsync(new() { ["RateLimiting:PublicApi:TenantPermitLimit"] = "3" });

        for (var i = 1; i <= 3; i++)
            Assert.Equal(HttpStatusCode.OK, await host.Status(Read, $"1.1.1.{i}", apiKey: "key-1"));

        using var refused = await host.Send(Read, "1.1.1.9", apiKey: "key-1");
        Assert.Equal(HttpStatusCode.TooManyRequests, refused.StatusCode);
        Assert.Equal("application/problem+json", refused.Content.Headers.ContentType?.MediaType);
        var body = await refused.Content.ReadAsStringAsync();
        Assert.Contains("\"title\"", body);
        Assert.Contains("\"error\"", body);

        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "1.1.1.9", apiKey: "key-2"));
    }

    [Fact]
    public async Task Callers_without_the_key_cannot_use_up_the_budget_of_the_studios_own_website()
    {
        await using var host = await Host.StartAsync(new() { ["RateLimiting:PublicApi:TenantPermitLimit"] = "2" });

        for (var i = 0; i < 2; i++)
            Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "6.6.6.6", origin: "https://one.ir"));

        Assert.Equal(HttpStatusCode.TooManyRequests, await host.Status(Read, "6.6.6.6", origin: "https://one.ir"));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "1.1.1.1", apiKey: "key-1"));
    }

    [Fact]
    public async Task Bookings_have_a_tighter_budget_than_reading()
    {
        await using var host = await Host.StartAsync(new() { ["RateLimiting:PublicApi:TenantWritePermitLimit"] = "1" });

        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "1.1.1.1", apiKey: "key-1", method: HttpMethod.Post));
        Assert.Equal(HttpStatusCode.TooManyRequests, await host.Status(Read, "1.1.1.1", apiKey: "key-1", method: HttpMethod.Post));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "1.1.1.1", apiKey: "key-1"));
    }

    [Fact]
    public async Task Website_reading_codes_and_bookings_have_separate_budgets_per_address()
    {
        await using var host = await Host.StartAsync(new()
        {
            ["RateLimiting:Site:OtpPermitLimit"] = "2",
            ["RateLimiting:Site:SubmitPermitLimit"] = "1"
        }, website: true);
        const string origin = "https://site.one.ir";

        Assert.Equal(HttpStatusCode.OK, await host.Status(Site + "/otp", "1.1.1.1", origin: origin));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Site + "/otp", "1.1.1.1", origin: origin));
        Assert.Equal(HttpStatusCode.TooManyRequests, await host.Status(Site + "/otp", "1.1.1.1", origin: origin));

        Assert.Equal(HttpStatusCode.OK, await host.Status(Site + "/submit", "1.1.1.1", origin: origin));
        Assert.Equal(HttpStatusCode.TooManyRequests, await host.Status(Site + "/submit", "1.1.1.1", origin: origin));

        Assert.Equal(HttpStatusCode.OK, await host.Status(Site, "1.1.1.1", origin: origin));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Site + "/otp", "2.2.2.2", origin: origin));
    }

    [Fact]
    public async Task Customers_behind_one_mobile_operator_address_are_not_blocked_by_the_defaults()
    {
        await using var host = await Host.StartAsync(new(), website: true);

        // Ten customers in the same minutes: ~30 reads, captcha + send + verify (with one retry), hold + submit each.
        for (var customer = 0; customer < 10; customer++)
        {
            for (var i = 0; i < 30; i++)
                Assert.Equal(HttpStatusCode.OK, await host.Status(Site, "5.5.5.5", origin: "https://site.one.ir"));
            for (var i = 0; i < 5; i++)
                Assert.Equal(HttpStatusCode.OK, await host.Status(Site + "/otp", "5.5.5.5", origin: "https://site.one.ir"));
            for (var i = 0; i < 2; i++)
                Assert.Equal(HttpStatusCode.OK, await host.Status(Site + "/submit", "5.5.5.5", origin: "https://site.one.ir"));
        }
    }

    [Fact]
    public async Task The_website_is_found_by_its_address_only_and_the_address_opens_nothing_else()
    {
        await using var host = await Host.StartAsync(new(), website: true);

        Assert.Equal(HttpStatusCode.OK, await host.Status(Site, "1.1.1.1", origin: "https://www.Site.one.ir"));
        // The panel domain is not a website, the API key is ignored there, and no origin means no studio.
        Assert.Equal(HttpStatusCode.Forbidden, await host.Status(Site, "1.1.1.1", origin: "https://one.ir"));
        Assert.Equal(HttpStatusCode.Forbidden, await host.Status(Site, "1.1.1.1", apiKey: "key-1"));
        Assert.Equal(HttpStatusCode.Forbidden, await host.Status(Site, "1.1.1.1", apiKey: "key-1", origin: "https://one.ir"));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Site, "1.1.1.1", apiKey: "key-2", origin: "https://site.one.ir"));
        // The website address reaches no other endpoint; the panel domain and the key still do.
        Assert.Equal(HttpStatusCode.Forbidden, await host.Status(Read, "1.1.1.1", origin: "https://site.one.ir"));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "1.1.1.1", origin: "https://one.ir"));
        Assert.Equal(HttpStatusCode.OK, await host.Status(Read, "1.1.1.1", apiKey: "key-1"));
    }

    [Fact]
    public async Task The_website_api_is_closed_until_the_platform_gives_it_to_the_studio()
    {
        await using var without = await Host.StartAsync(new());
        Assert.Equal(HttpStatusCode.Forbidden, await without.Status(Site, "1.1.1.1", origin: "https://site.one.ir"));

        await using var with = await Host.StartAsync(new(), website: true);
        Assert.Equal(HttpStatusCode.OK, await with.Status(Site, "1.1.1.1", origin: "https://site.one.ir"));
    }

    [Fact]
    public void The_website_is_offered_to_the_platform_admin()
        => Assert.True(TenantFeatureCatalog.Contains(TenantFeatureKeys.BookingWebsite));

    [Fact]
    public void Every_api_site_controller_uses_the_guarded_base()
        => Assert.All(typeof(SiteBaseController).Assembly.GetTypes()
                .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
                .Where(t => t.GetCustomAttributes<RouteAttribute>(true).Any(r => r.Template.StartsWith("api/site", StringComparison.OrdinalIgnoreCase)))
                .Where(t => t != typeof(SiteLeadsController) && t != typeof(SiteBookingAddressController)),
            t => Assert.True(typeof(SiteBaseController).IsAssignableFrom(t), t.Name));

    /// <summary>The exceptions under <c>api/site</c>: called by the studio's website server, so by key instead of by origin.</summary>
    [Theory]
    [InlineData(typeof(SiteLeadsController))]
    [InlineData(typeof(SiteBookingAddressController))]
    public void What_the_studio_website_calls_needs_its_key_and_has_the_public_limits(Type controller)
    {
        Assert.NotNull(controller.GetCustomAttribute<RequireApiKeyAttribute>());
        Assert.True(typeof(PublicBaseController).IsAssignableFrom(controller));
    }

    [Theory]
    [InlineData("10.0.0.1", "10.0.0.1")]
    [InlineData("::ffff:10.0.0.1", "10.0.0.1")]
    [InlineData("2001:db8:1:2:3:4:5:6", "20010DB800010002/64")]
    [InlineData("2001:db8:1:2:ffff::1", "20010DB800010002/64")]
    public void Addresses_are_partitioned_by_owner(string address, string expected)
        => Assert.Equal(expected, ClientAddress.PartitionKey(IPAddress.Parse(address)));

    [Fact]
    public void Invalid_limits_fail_validation()
    {
        Assert.Throws<OptionsValidationException>(() => Bind<PublicApiRateLimitOptions>("RateLimiting:PublicApi:TenantPermitLimit"));
        Assert.Throws<OptionsValidationException>(() => Bind<SiteRateLimitOptions>("RateLimiting:Site:OtpPermitLimit"));

        static T Bind<T>(string key) where T : class
        {
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { [key] = "0" }).Build();
            using var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration).AddCustomRateLimiting().BuildServiceProvider();
            return services.GetRequiredService<IOptions<T>>().Value;
        }
    }

    public class PublicProbeController : PublicBaseController
    {
        [HttpGet] public IActionResult Get() => Ok();
        [HttpPost, Consumes("text/plain")] public IActionResult Post() => Ok();
    }

    public class SiteProbeController : SiteBaseController
    {
        [HttpGet("probe")] public IActionResult Get() => Ok();
        [HttpGet("probe/otp"), EnableRateLimiting(RateLimitPolicies.SiteOtp)] public IActionResult Otp() => Ok();
        [HttpGet("probe/submit"), EnableRateLimiting(RateLimitPolicies.SiteSubmit)] public IActionResult Submit() => Ok();
    }

    private sealed class Probes : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
        {
            feature.Controllers.Clear();
            feature.Controllers.Add(typeof(PublicProbeController).GetTypeInfo());
            feature.Controllers.Add(typeof(SiteProbeController).GetTypeInfo());
        }
    }

    private sealed class Directory : ITenantDirectory
    {
        private static Task<TenantContext?> Find(int id) => Task.FromResult<TenantContext?>(id == 0 ? null : new TenantContext { TenantId = id });
        public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken ct) => Find(apiKey switch { "key-1" => 1, "key-2" => 2, _ => 0 });
        public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken ct) => Find(domain == "one.ir" ? 1 : 0);
        public Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<TenantContext?> FindActiveByWebsiteAsync(string host, CancellationToken ct) => Find(host == "site.one.ir" ? 1 : 0);
        public void Evict(string apiKey, params string[] domainNames) { }
    }

    private sealed class Host(WebApplication app, HttpClient client) : IAsyncDisposable
    {
        public static async Task<Host> StartAsync(Dictionary<string, string?> settings, bool website = false)
        {
            var builder = WebApplication.CreateEmptyBuilder(new());
            builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
            builder.Configuration.AddInMemoryCollection(settings);
            builder.Services.AddLogging().AddRouting().AddProblemDetails().AddHttpContextAccessor();
            builder.Services.AddCustomRateLimiting();
            builder.Services.AddSingleton<ITenantDirectory, Directory>().AddSingleton<ICurrentTenantService, TenantService>();
            builder.Services.AddMediatR(c => c.RegisterServicesFromAssemblyContaining<IsTenantFeatureEnabledQuery>());
            builder.Services.AddScoped(_ =>
            {
                var (uow, _) = ScheduleNotificationDoubles.Create();
                uow.TenantFeatures.Add(new TenantFeature { TenantId = 1, Key = TenantFeatureKeys.BookingWebsite, Enabled = website });
                return uow;
            });
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().ConfigureApplicationPartManager(m => m.FeatureProviders.Add(new Probes()));

            var app = builder.Build();
            app.Use((context, next) =>
            {
                context.Connection.RemoteIpAddress = IPAddress.Parse(context.Request.Headers["X-Test-Address"].ToString());
                return next();
            });
            // The order of Program.cs: limiter, then tenant resolution.
            app.UseRouting();
            app.UseRateLimiter();
            app.UseMiddleware<TenantValidationMiddleware>();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();
            return new Host(app, new HttpClient { BaseAddress = new Uri(app.Urls.Single()) });
        }

        public async Task<HttpResponseMessage> Send(string path, string address, string? apiKey = null, string? origin = null, HttpMethod? method = null)
        {
            using var request = new HttpRequestMessage(method ?? HttpMethod.Get, path);
            if (method == HttpMethod.Post)
                request.Content = new StringContent("x");
            request.Headers.Add("X-Test-Address", address);
            if (apiKey != null) request.Headers.Add("x-api-key", apiKey);
            if (origin != null) request.Headers.Add("Origin", origin);
            return await client.SendAsync(request);
        }

        public async Task<HttpStatusCode> Status(string path, string address, string? apiKey = null, string? origin = null, HttpMethod? method = null)
        {
            using var response = await Send(path, address, apiKey, origin, method);
            return response.StatusCode;
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }
}
