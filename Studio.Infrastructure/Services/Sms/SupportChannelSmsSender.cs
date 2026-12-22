using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.SupportTickets;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Services.Sms;

/// <summary>
/// The registered <see cref="ISmsSender"/>: Kavenegar, unless <see cref="SmsOptions.RedirectToSupportChannel"/> is on.
/// Then the text goes to the channel and chat chosen for error reports. A failed redirect is a failed SMS: it never
/// falls back to Kavenegar, because a stage database can hold the numbers of real customers.
/// </summary>
internal sealed class SupportChannelSmsSender(
    KavenegarSmsSender kavenegar,
    ISupportTicketStore store,
    IEnumerable<ISupportNotifier> notifiers,
    IOptionsMonitor<SmsOptions> options,
    IOptionsMonitor<SupportTicketOptions> supportOptions,
    IHostEnvironment environment) : ISmsSender
{
    /// <summary>Messengers refuse a message above 4096 characters; an SMS text may be 4000 before the header.</summary>
    internal const int MaxLength = 4000;

    public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
        => options.CurrentValue.RedirectToSupportChannel
            ? RedirectAsync("پیامک", tenantId, receiver, text, ct)
            : kavenegar.SendSmsAsync(tenantId, receiver, text, ct);

    public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
        => options.CurrentValue.RedirectToSupportChannel
            ? RedirectAsync("پیامک رمز یکبار مصرف", tenantId, receiver, text, ct)
            : kavenegar.SendSmsOTPAsync(tenantId, receiver, text, ct);

    private async Task<Result<SendSmsResult>> RedirectAsync(
        string kind, int tenantId, string receiver, string text, CancellationToken ct)
    {
        var setting = await store.GetSettingAsync(ct);
        var channel = setting?.Channel ?? SupportNotificationChannel.Off;
        var notifier = notifiers.FirstOrDefault(x => x.Channel == channel);
        if (notifier == null)
            return Result<SendSmsResult>.Failed("پیامک‌های این محیط به پیام‌رسان فرستاده می‌شوند، ولی کانال اطلاع‌رسانی گزارش خطا خاموش است.");

        var label = supportOptions.CurrentValue.EnvironmentLabel;
        var message = $"{kind} ({(string.IsNullOrWhiteSpace(label) ? environment.EnvironmentName : label)})\n"
            + $"آتلیه: {await store.GetTenantNameAsync(tenantId, ct)}\nگیرنده: {receiver}\n\n{text}";
        if (message.Length > MaxLength)
            message = message[..(MaxLength - 1)] + "…";

        var error = await notifier.SendAsync(setting!.ChatIdOf(channel), message, ct);
        return error == null
            ? Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = $"redirect-{Guid.NewGuid():N}", Cost = 0 })
            : Result<SendSmsResult>.Failed($"ارسال پیامک به پیام‌رسان ناموفق بود: {error}");
    }
}
