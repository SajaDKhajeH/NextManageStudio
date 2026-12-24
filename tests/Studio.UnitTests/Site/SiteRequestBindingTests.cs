using MediatR;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.ApplicationParts;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Studio.Api.Controllers.Site;
using Studio.Api.Filter;
using Studio.Api.Helpers;
using Studio.Api.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Site.Public;
using Studio.Application.Features.TenantFeatures;
using Studio.Application.Features.Transactions.Commands.OnlinePaymentSetResult;
using Studio.Shared.Tenancy;
using System.Net;
using System.Net.Http.Json;
using System.Reflection;

namespace Studio.UnitTests.Site;

/// <summary>
/// What the website really sends must reach the handlers. MVC refuses a missing non-nullable value by itself, before any of our
/// code, with an answer that has no message for the customer.
/// </summary>
public class SiteRequestBindingTests
{
    [Fact]
    public async Task A_booking_without_a_receipt_reaches_the_handler()
    {
        await using var host = await Host.StartAsync();
        using var form = new MultipartFormDataContent { { new StringContent("{\"a\":1}"), "data" } };

        Assert.Equal(HttpStatusCode.OK, await host.Post("/api/site/requests", form));

        var command = Assert.IsType<SubmitSiteRequestCommand>(host.Sent);
        Assert.Equal("{\"a\":1}", command.DataJson);
        Assert.Null(command.Receipt);
    }

    [Fact]
    public async Task A_booking_with_a_receipt_reaches_the_handler_with_the_file()
    {
        await using var host = await Host.StartAsync();
        using var form = new MultipartFormDataContent
        {
            { new StringContent("{}"), "data" },
            { new ByteArrayContent([1, 2, 3]), "receipt", "r.jpg" }
        };

        Assert.Equal(HttpStatusCode.OK, await host.Post("/api/site/requests", form));

        Assert.Equal(new byte[] { 1, 2, 3 }, Assert.IsType<SubmitSiteRequestCommand>(host.Sent).Receipt);
    }

    [Fact]
    public async Task A_booking_without_the_form_is_refused_by_the_handler_which_has_a_message()
    {
        await using var host = await Host.StartAsync();
        using var form = new MultipartFormDataContent { { new StringContent("x"), "other" } };

        await host.Post("/api/site/requests", form);

        Assert.Null(Assert.IsType<SubmitSiteRequestCommand>(host.Sent).DataJson);
    }

    [Fact]
    public async Task A_return_from_the_gateway_without_its_parameters_reaches_the_handler()
    {
        await using var host = await Host.StartAsync();

        // The website sends empty strings for what the gateway left out of the address.
        Assert.Equal(HttpStatusCode.OK, await host.Post("/api/site/payments/result",
            JsonContent.Create(new { transaction = "t", authority = "", status = "" })));

        Assert.IsType<CompleteSitePaymentCommand>(host.Sent);
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = 1 };
    }

    private sealed class Controllers : IApplicationFeatureProvider<ControllerFeature>
    {
        public void PopulateFeature(IEnumerable<ApplicationPart> parts, ControllerFeature feature)
        {
            feature.Controllers.Clear();
            feature.Controllers.Add(typeof(SiteBookingController).GetTypeInfo());
            feature.Controllers.Add(typeof(SitePaymentController).GetTypeInfo());
        }
    }

    /// <summary>Records the command instead of running it; the website is on for the studio.</summary>
    private sealed class Recorder : IMediator
    {
        public object? Sent { get; private set; }

        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken cancellationToken = default)
        {
            if (request is IsTenantFeatureEnabledQuery)
                return Task.FromResult((TResponse)(object)true);
            Sent = request;
            object answer = request switch
            {
                SubmitSiteRequestCommand => Result<SiteSubmitResultDto>.Ok(null!),
                CompleteSitePaymentCommand => Result<OnlinePaymentSetResultDto>.Ok(null!),
                _ => throw new NotSupportedException(request.GetType().Name)
            };
            return Task.FromResult((TResponse)answer);
        }

        public Task Send<TRequest>(TRequest request, CancellationToken cancellationToken = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Publish(object notification, CancellationToken cancellationToken = default) => throw new NotSupportedException();
        public Task Publish<TNotification>(TNotification notification, CancellationToken cancellationToken = default) where TNotification : INotification => throw new NotSupportedException();
    }

    private sealed class Host(WebApplication app, HttpClient client, Recorder recorder) : IAsyncDisposable
    {
        public object? Sent => recorder.Sent;

        public static async Task<Host> StartAsync()
        {
            var tokens = new SiteSessionTokens(
                Options.Create(new JwtOptions { Secret = "0123456789-0123456789-0123456789-ab", Issuer = "i", Audience = "a" }), TimeProvider.System);
            var recorder = new Recorder();
            var builder = WebApplication.CreateEmptyBuilder(new());
            builder.WebHost.UseKestrelCore().UseUrls("http://127.0.0.1:0");
            builder.Services.AddLogging().AddRouting().AddAuthorization();
            builder.Services.AddSingleton<IMediator>(recorder).AddSingleton<ISender>(recorder)
                .AddSingleton<ICurrentTenantService, Tenant>().AddSingleton<ISiteSessionTokens>(tokens);
            builder.Services.AddControllers().ConfigureApplicationPartManager(m => m.FeatureProviders.Add(new Controllers()));

            var app = builder.Build();
            app.UseRouting();
            app.UseAuthorization();
            app.MapControllers();
            await app.StartAsync();

            var client = new HttpClient { BaseAddress = new Uri(app.Urls.Single()) };
            client.DefaultRequestHeaders.Add(SiteSessionAttribute.HeaderName, tokens.Issue(1, "09121234567").Token);
            return new Host(app, client, recorder);
        }

        public async Task<HttpStatusCode> Post(string path, HttpContent content)
        {
            using var response = await client.PostAsync(path, content);
            return response.StatusCode;
        }

        public async ValueTask DisposeAsync()
        {
            client.Dispose();
            await app.DisposeAsync();
        }
    }
}
