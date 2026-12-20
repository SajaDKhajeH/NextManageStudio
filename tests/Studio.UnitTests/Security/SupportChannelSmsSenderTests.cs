using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;
using Studio.Domain.Repositories;
using Studio.Infrastructure;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Sms;
using System.Net;
using System.Reflection;

namespace Studio.UnitTests.Security;

/// <summary>Stage sends every SMS to the error-report chat; every other server keeps sending through Kavenegar.</summary>
public class SupportChannelSmsSenderTests
{
    private const string Mobile = "09132391801";

    private sealed class Monitor<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;
        public T Get(string? name) => value;
        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    private sealed class Env : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "Production";
        public string ApplicationName { get; set; } = "Studio.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class Eitaa(string? error) : ISupportNotifier
    {
        public List<(string ChatId, string Text)> Sent { get; } = [];
        public SupportNotificationChannel Channel => SupportNotificationChannel.Eitaa;
        public bool IsConfigured => true;
        public Task<string> SendAsync(string chatId, string text, CancellationToken ct)
        {
            Sent.Add((chatId, text));
            return Task.FromResult(error!);
        }
    }

    private sealed class Kavenegar : HttpMessageHandler, IHttpClientFactory
    {
        public int Calls;
        public HttpClient CreateClient(string name) => new(this, disposeHandler: false) { BaseAddress = KavenegarSmsSender.BaseAddress };
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Calls++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"return":{"status":200},"entries":[{"messageid":77,"cost":120}]}""")
            });
        }
    }

    /// <summary>Answers only the members the sender may use; anything else fails the test.</summary>
    public class Stub : DispatchProxy
    {
        public SupportNotificationSetting? Setting;
        protected override object Invoke(MethodInfo? method, object?[]? args) => method!.Name switch
        {
            nameof(ISupportTicketStore.GetSettingAsync) => Task.FromResult(Setting),
            nameof(ISupportTicketStore.GetTenantNameAsync) => Task.FromResult("آتلیه الف"),
            nameof(ISettingRepo.GetSettingsAsync) => Task.FromResult(
                new Dictionary<string, string> { ["KavenegarApiKey"] = "K", ["KavenegarSender"] = "1" }),
            _ => throw new NotSupportedException(method.Name)
        };
    }

    private static (ISmsSender Sender, Eitaa Eitaa, Kavenegar Kavenegar) Create(
        bool redirect, SupportNotificationChannel channel = SupportNotificationChannel.Eitaa, string? error = null)
    {
        var store = DispatchProxy.Create<ISupportTicketStore, Stub>();
        ((Stub)(object)store).Setting = new SupportNotificationSetting { Channel = channel, EitaaChatId = "12345" };
        var kavenegar = new Kavenegar();
        var eitaa = new Eitaa(error);
        var sender = new SupportChannelSmsSender(
            new KavenegarSmsSender(kavenegar, DispatchProxy.Create<ISettingRepo, Stub>(), NullLogger<KavenegarSmsSender>.Instance),
            store, [eitaa],
            new Monitor<SmsOptions>(new SmsOptions { RedirectToSupportChannel = redirect }),
            new Monitor<SupportTicketOptions>(new SupportTicketOptions { EnvironmentLabel = "Stage" }), new Env());
        return (sender, eitaa, kavenegar);
    }

    private static Task<Result<SendSmsResult>> Send(ISmsSender sender, bool otp, string text = "کد: 123456")
        => otp ? sender.SendSmsOTPAsync(1, Mobile, text, default) : sender.SendSmsAsync(1, Mobile, text, default);

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task On_stage_every_sms_goes_to_the_error_report_chat_only(bool otp)
    {
        var (sender, eitaa, kavenegar) = Create(redirect: true);

        var result = await Send(sender, otp);

        Assert.True(result.Success, result.Message);
        Assert.False(string.IsNullOrEmpty(result.Data.MessageId));
        Assert.Equal(0, kavenegar.Calls);
        var (chatId, text) = Assert.Single(eitaa.Sent);
        Assert.Equal("12345", chatId);
        foreach (var part in new[] { "Stage", "آتلیه الف", Mobile, "کد: 123456" })
            Assert.Contains(part, text);
        Assert.Equal(otp, text.Contains("رمز یکبار مصرف"));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Without_the_switch_kavenegar_sends(bool otp)
    {
        var (sender, eitaa, kavenegar) = Create(redirect: false);

        var result = await Send(sender, otp);

        Assert.Equal("77", result.Data.MessageId);
        Assert.Equal(1, kavenegar.Calls);
        Assert.Empty(eitaa.Sent);
    }

    [Theory]
    [InlineData(SupportNotificationChannel.Off, null)]
    [InlineData(SupportNotificationChannel.Eitaa, "HTTP 429")]
    public async Task A_failed_redirect_never_reaches_a_phone(SupportNotificationChannel channel, string? error)
    {
        var (sender, _, kavenegar) = Create(redirect: true, channel, error);

        Assert.False((await Send(sender, otp: true)).Success);
        Assert.False((await Send(sender, otp: false)).Success);
        Assert.Equal(0, kavenegar.Calls);
    }

    [Fact]
    public async Task A_long_sms_is_cut_to_what_the_messenger_accepts()
    {
        var (sender, eitaa, _) = Create(redirect: true);

        Assert.True((await Send(sender, otp: false, new string('x', 4000))).Success);
        Assert.Equal(SupportChannelSmsSender.MaxLength, Assert.Single(eitaa.Sent).Text.Length);
    }

    [Fact]
    public async Task On_stage_a_studio_without_a_kavenegar_account_can_send()
        => Assert.True(await new SettingRepo(null!, new Monitor<SmsOptions>(new SmsOptions { RedirectToSupportChannel = true }))
            .HasSmsConfigAsync(1, default));

    [Theory]
    [InlineData(null, false)]
    [InlineData("true", true)]
    public void The_switch_is_off_unless_configuration_turns_it_on(string? value, bool expected)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Sms:RedirectToSupportChannel"] = value }).Build();
        var services = new ServiceCollection().AddSingleton<IConfiguration>(configuration);
        services.RegisterInfrastructureServices(configuration);

        Assert.Equal(typeof(SupportChannelSmsSender), services.Last(x => x.ServiceType == typeof(ISmsSender)).ImplementationType);
        using var provider = services.BuildServiceProvider();
        Assert.Equal(expected, provider.GetRequiredService<IOptions<SmsOptions>>().Value.RedirectToSupportChannel);
    }
}
