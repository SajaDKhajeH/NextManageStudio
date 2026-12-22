using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Site.Public;
using Studio.Domain.Entities;
using Studio.UnitTests.Schedules;
using static Studio.UnitTests.Schedules.ScheduleNotificationDoubles;

namespace Studio.UnitTests.Site;

/// <summary>The demo shows the booking website's code on the page and texts nobody; anywhere else the code never leaves by HTTP.</summary>
public class SiteDemoOtpTests
{
    private sealed class Captcha : ICaptchaStore
    {
        public Task<bool> TryConsumeAsync(long captchaId, string code, int tenantId, DateTime now, CancellationToken ct) => Task.FromResult(true);
    }

    private sealed class Tokens : ISiteSessionTokens
    {
        public string Hashed = "";
        public (string Token, DateTime ExpiresUtc) Issue(int tenantId, string mobile) => throw new NotSupportedException();
        public (int TenantId, string Mobile)? TryRead(string token) => throw new NotSupportedException();
        public byte[] HashCode(int tenantId, string mobile, string code) { Hashed = code; return [1]; }
    }

    private sealed class Sms : ISmsSender
    {
        public readonly List<string> Texts = [];
        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            Texts.Add(text);
            return Task.FromResult(Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = "fake", Cost = 0 }));
        }
    }

    private static async Task<(Result<SendSiteOtpDto> Result, Sms Sms, Tokens Tokens)> Send(bool demo)
    {
        var (uow, _) = Create();
        uow.SiteProfiles.Add(new SiteProfile { Enabled = true });
        var (sms, tokens) = (new Sms(), new Tokens());
        var handler = new SendSiteOtpCommandHandler(new ScheduleNotificationDoubles.Tenant(), uow, new Captcha(), sms, tokens,
            Options.Create(new OtpDeliveryOptions()), Options.Create(new DemoOptions { Enabled = demo }), TimeProvider.System);
        var result = await handler.Handle(new SendSiteOtpCommand(1, "abcd", "09121234567", "127.0.0.1"), default);
        return (result, sms, tokens);
    }

    [Fact]
    public async Task Demo_returns_the_code_it_stored_and_sends_no_sms()
    {
        var (result, sms, tokens) = await Send(demo: true);

        Assert.True(result.Success);
        Assert.Equal(tokens.Hashed, result.Data.DemoCode);
        Assert.Matches("^[0-9]{6}$", result.Data.DemoCode);
        Assert.Empty(sms.Texts);
    }

    [Fact]
    public async Task Without_demo_the_code_goes_by_sms_only()
    {
        var (result, sms, tokens) = await Send(demo: false);

        Assert.True(result.Success);
        Assert.Null(result.Data.DemoCode);
        Assert.Contains(tokens.Hashed, Assert.Single(sms.Texts));
        Assert.DoesNotContain(tokens.Hashed, result.Message);
    }
}
