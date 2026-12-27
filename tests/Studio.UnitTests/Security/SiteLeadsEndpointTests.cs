using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Studio.Api.Controllers.Public;
using Studio.Api.Extensions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Site.Leads;
using Studio.Application.Features.Site.Public;
using Studio.Infrastructure.Middlewares;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Tenancy;
using System.Net;
using System.Reflection;
using System.Text;

namespace Studio.UnitTests.Security;

/// <summary>
/// <c>POST api/site/leads</c> and <c>GET api/site/booking-address</c> over real HTTP: only the studio's random key opens them, and
/// only success answers 2xx.
/// </summary>
public class SiteLeadsEndpointTests
{
    private const string Key = "6f1c0b2d9e8a47535d2f6a1b0c9d8e7f6f1c0b2d9e8a47535d2f6a1b0c9d8e7f";
    private const string OldKey = "0_a-studio-with-a-long-address.one.ir_0";
    private const string Body = """
        {"id":"0197a000-0000-7000-8000-000000000001","referenceCode":"ST-1","kind":"Consultation","source":"Site",
         "fullName":"نرگس احمدی","mobile":"09121234567","message":null,"createdAt":"2026-12-24T10:00:00+00:00","later":1}
        """;

    [Fact]
    public async Task The_key_of_the_studio_opens_it_and_the_answer_has_the_id()
    {
        var sender = new Sender(Result<SiteLeadDto>.Ok(new SiteLeadDto(77)));
        await using var host = await Host.StartAsync(sender);

        using var response = await host.Post(Body, Key);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(77, json.RootElement.GetProperty("data").GetProperty("id").GetInt64());
        Assert.Equal(1, sender.TenantId);
        Assert.Equal("نرگس احمدی", sender.Received!.FullName);
        Assert.Equal(new DateTimeOffset(2026, 12, 24, 10, 0, 0, TimeSpan.Zero), sender.Received.CreatedAt);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData(null, "https://one.ir")] // the panel's address finds the studio, but anybody can send it
    [InlineData("unknown-key-unknown-key-unknown-key-unknown", "https://one.ir")]
    [InlineData(OldKey, null)] // belongs to an active studio, but follows from its domain
    public async Task Nothing_else_opens_it(string? key, string? origin)
    {
        var sender = new Sender(Result<SiteLeadDto>.Ok(new SiteLeadDto(77)));
        await using var host = await Host.StartAsync(sender);

        using var response = await host.Post(Body, key, origin);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Null(sender.Received);
        Assert.DoesNotContain("key", await response.Content.ReadAsStringAsync(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>The website deletes a request from its queue at any 2xx: a failure that answers 200 would lose it.</summary>
    [Fact]
    public async Task A_failure_never_answers_2xx()
    {
        foreach (var type in Enum.GetValues<ErrorType>().Where(x => x != ErrorType.None))
        {
            await using var host = await Host.StartAsync(new Sender(new Result<SiteLeadDto> { Success = false, ErrorType = type }));
            using var response = await host.Post(Body, Key);
            Assert.True((int)response.StatusCode >= 400, $"{type}: {response.StatusCode}");
        }
        await using var plain = await Host.StartAsync(new Sender(Result<SiteLeadDto>.Failed("no")));
        using var failed = await plain.Post(Body, Key);
        Assert.True((int)failed.StatusCode >= 400, failed.StatusCode.ToString());
    }

    [Theory]
    [InlineData("{\"id\":\"not a guid\"}", HttpStatusCode.BadRequest)]
    [InlineData("", HttpStatusCode.BadRequest)]
    public async Task Broken_bodies_are_refused(string body, HttpStatusCode expected)
    {
        await using var host = await Host.StartAsync(new Sender(Result<SiteLeadDto>.Ok(new SiteLeadDto(1))));
        using var response = await host.Post(body, Key);
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task A_huge_body_is_refused()
    {
        var sender = new Sender(Result<SiteLeadDto>.Ok(new SiteLeadDto(1)));
        await using var host = await Host.StartAsync(sender);
        using var response = await host.Post($$"""{"message":"{{new string('a', 70_000)}}"}""", Key);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Null(sender.Received);
    }

    [Theory]
    [InlineData(Key, null, HttpStatusCode.OK)]
    [InlineData(null, null, HttpStatusCode.Forbidden)]
    [InlineData(null, "https://one.ir", HttpStatusCode.Forbidden)]
    [InlineData(OldKey, null, HttpStatusCode.Forbidden)]
    public async Task The_booking_address_is_read_with_the_same_key(string? key, string? origin, HttpStatusCode expected)
    {
        var sender = new Sender(Result<BookingAddressDto>.Ok(new BookingAddressDto("https://book.one.ir")));
        await using var host = await Host.StartAsync(sender);

        using var response = await host.GetBookingAddress(key, origin);

        var body = await response.Content.ReadAsStringAsync();
        Assert.Equal(expected, response.StatusCode);
        Assert.Equal(expected == HttpStatusCode.OK, body.Contains("book.one.ir", StringComparison.Ordinal));
        if (expected != HttpStatusCode.OK)
            return;
        using var json = System.Text.Json.JsonDocument.Parse(body);
        Assert.Equal("https://book.one.ir", json.RootElement.GetProperty("data").GetProperty("url").GetString());
        Assert.Equal(1, sender.TenantId);
    }

    /// <summary>The website takes "no address" off its pages, so it has to be told apart from a failure.</summary>
    [Fact]
    public async Task No_booking_address_is_an_answer_and_not_a_failure()
    {
        await using var none = await Host.StartAsync(new Sender(Result<BookingAddressDto>.Ok(new BookingAddressDto(null!))));
        using var response = await none.GetBookingAddress(Key);
        using var json = System.Text.Json.JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, json.RootElement.GetProperty("data").GetProperty("url").ValueKind);

        await using var broken = await Host.StartAsync(new Sender(Result<BookingAddressDto>.Failed("no")));
        using var failed = await broken.GetBookingAddress(Key);
        Assert.True((int)failed.StatusCode >= 400, failed.StatusCode.ToString());
    }

    private sealed class Sender(Result answer) : ISender
    {
        public ReceiveSiteLeadCommand? Received { get; private set; }
        public int? TenantId { get; private set; }
        public Func<int?> CurrentTenant { get; set; } = () => null;

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
        {
            Received = request as ReceiveSiteLeadCommand;
            TenantId = CurrentTenant();
            return Task.FromResult((TResponse)(object)answer);
        }
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    private sealed class Directory : ITenantDirectory
    {
        private static Task<TenantContext?> Find(bool known) => Task.FromResult(known ? new TenantContext { TenantId = 1 } : null);
        public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken ct) => Find(apiKey is Key or OldKey);
        public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken ct) => Find(domain == "one.ir");
        public Task<TenantContext?> FindActiveByWebsiteAsync(string host, CancellationToken ct) => Find(false);
        public Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken ct) => throw new NotSupportedException();
        public void Evict(string apiKey, params string[] domainNames) { }
    }

    private sealed class OnlyThese : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
        {
            feature.Controllers.Clear();
            feature.Controllers.Add(typeof(SiteLeadsController).GetTypeInfo());
            feature.Controllers.Add(typeof(SiteBookingAddressController).GetTypeInfo());
        }
    }

    private sealed class Host(WebApplication app, HttpClient client) : IAsyncDisposable
    {
        public static async Task<Host> StartAsync(Sender sender)
        {
            var builder = WebApplication.CreateEmptyBuilder(new());
            builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
            builder.Services.AddLogging().AddRouting().AddProblemDetails().AddHttpContextAccessor();
            builder.Services.AddCustomRateLimiting();
            builder.Services.AddSingleton<ITenantDirectory, Directory>().AddSingleton<ICurrentTenantService, TenantService>();
            builder.Services.AddSingleton<ISender>(sender);
            builder.Services.AddAuthorization();
            builder.Services.AddControllers().ConfigureApplicationPartManager(m => m.FeatureProviders.Add(new OnlyThese()));

            var app = builder.Build();
            // The order of Program.cs: limiter, then tenant resolution.
            app.UseRouting();
            app.UseRateLimiter();
            app.UseMiddleware<TenantValidationMiddleware>();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();
            sender.CurrentTenant = () => app.Services.GetRequiredService<ICurrentTenantService>().CurrentTenant?.TenantId;
            return new Host(app, new HttpClient { BaseAddress = new Uri(app.Urls.Single()) });
        }

        public Task<HttpResponseMessage> Post(string body, string? key, string? origin = null)
            => Send(new(HttpMethod.Post, "/api/site/leads") { Content = new StringContent(body, Encoding.UTF8, "application/json") }, key, origin);

        public Task<HttpResponseMessage> GetBookingAddress(string? key, string? origin = null)
            => Send(new(HttpMethod.Get, "/api/site/booking-address"), key, origin);

        private async Task<HttpResponseMessage> Send(HttpRequestMessage message, string? key, string? origin)
        {
            using var request = message;
            if (key != null) request.Headers.Add("x-api-key", key);
            if (origin != null) request.Headers.Add("Origin", origin);
            return await client.SendAsync(request);
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }
}
