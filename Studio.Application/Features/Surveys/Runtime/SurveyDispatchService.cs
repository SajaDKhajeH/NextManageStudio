using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Runtime;

public sealed record SurveyDispatchSummary(int Sent, int Failed, int Cancelled, int Expired, int Reminded);

/// <summary>Builds the survey link from trusted configuration only (never from a request Host header).</summary>
public static class SurveyLinkBuilder
{
    public static string Build(SurveyOptions options, string tenantDomain, string token)
    {
        var origin = !string.IsNullOrWhiteSpace(options.PublicBaseUrl) ? options.PublicBaseUrl.Trim().TrimEnd('/')
            : !string.IsNullOrWhiteSpace(tenantDomain) ? "https://" + tenantDomain.Trim().TrimEnd('/')
            : null;
        if (origin is null || !Uri.TryCreate(origin, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            return null;
        return $"{uri.GetLeftPart(UriPartial.Authority)}{uri.AbsolutePath.TrimEnd('/')}/Survey.aspx?token={Uri.EscapeDataString(token)}";
    }
}

/// <summary>
/// Sends due invitations and their single reminder through the existing SMS provider port, expires old links and cancels
/// invitations that can no longer be sent. A row is claimed (optimistic concurrency) before the provider call, so two
/// workers can never both send; a provider answer that is not known (<see cref="ErrorType.OutcomeUnknown"/> or an
/// exception) is never retried blindly.
/// </summary>
public sealed class SurveyDispatchService(
    IStudioUnitOfWork uow, ISmsSender sms, ISurveyTokenService tokens, IOptions<SurveyOptions> options, ILogger<SurveyDispatchService> logger)
{
    private const int BatchSize = 50;
    internal const int MaxAttempts = 3;
    private static readonly TimeSpan[] Backoff = [TimeSpan.FromMinutes(5), TimeSpan.FromMinutes(30)];

    public async Task<SurveyDispatchSummary> RunAsync(int tenantId, DateTime now, CancellationToken ct)
    {
        uow.UseTenant(tenantId);
        int sent = 0, failed = 0, cancelled = 0, expired = 0, reminded = 0;

        var setting = await uow.SurveySettings.AsNoTracking().FirstOrDefaultAsync(ct);
        if (setting is null)
            return new SurveyDispatchSummary(0, 0, 0, 0, 0);
        var domain = await uow.Tenants.AsNoTracking().Where(t => t.Id == tenantId).Select(t => t.DomainName).FirstOrDefaultAsync(ct);

        // Links that ran out stay expired whatever the switch says (history is kept).
        foreach (var inv in await uow.SurveyInvitations.Where(i => i.Status == SurveyInvitationStatus.Sent && i.ExpiresAtUtc <= now).Take(BatchSize).ToListAsync(ct))
        {
            inv.Status = SurveyInvitationStatus.Expired;
            inv.ReminderDueAtUtc = null;
            expired++;
        }

        // A claim older than its window means the provider answer was lost: never send again on a guess.
        foreach (var inv in await uow.SurveyInvitations.Where(i => i.Status == SurveyInvitationStatus.Queued && i.NextAttemptAtUtc <= now).Take(BatchSize).ToListAsync(ct))
        {
            inv.Status = SurveyInvitationStatus.Failed;
            inv.StatusReason = "نتیجه ارسال از سرویس پیامک نامشخص ماند؛ برای جلوگیری از ارسال تکراری دوباره ارسال نشد. اگر پیامک رسیده باشد، لینک آن کار می‌کند";
            inv.NextAttemptAtUtc = null;
            failed++;
        }
        await SaveAsync(tenantId, ct);

        if (!setting.Enabled)
            return new SurveyDispatchSummary(sent, failed, cancelled, expired, reminded);

        // ---- initial SMS
        var dueIds = await uow.SurveyInvitations.AsNoTracking()
            .Where(i => i.Status == SurveyInvitationStatus.Scheduled && i.DueAtUtc <= now && (i.NextAttemptAtUtc == null || i.NextAttemptAtUtc <= now))
            .OrderBy(i => i.DueAtUtc).Select(i => i.Id).Take(BatchSize).ToListAsync(ct);
        foreach (var id in dueIds)
        {
            ct.ThrowIfCancellationRequested();
            // One fresh row per iteration: a failed claim clears the tracker, which must not strand the rest of the batch.
            var inv = await uow.SurveyInvitations.FirstOrDefaultAsync(i => i.Id == id && i.Status == SurveyInvitationStatus.Scheduled, ct);
            if (inv is null)
                continue;
            try
            {
                var outcome = await SendInitialAsync(inv, setting, domain, tenantId, now, ct);
                if (outcome == Outcome.Sent) sent++;
                else if (outcome == Outcome.Cancelled) cancelled++;
                else if (outcome == Outcome.Failed) failed++;
                await SaveAsync(tenantId, ct);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Survey invitation {InvitationId} of tenant {TenantId} failed unexpectedly", inv.Id, tenantId);
            }
        }

        // ---- reminders
        var reminderIds = await uow.SurveyInvitations.AsNoTracking()
            .Where(i => i.Status == SurveyInvitationStatus.Sent && i.ReminderDueAtUtc != null && i.ReminderDueAtUtc <= now && i.ReminderSentAtUtc == null)
            .OrderBy(i => i.ReminderDueAtUtc).Select(i => i.Id).Take(BatchSize).ToListAsync(ct);
        foreach (var id in reminderIds)
        {
            ct.ThrowIfCancellationRequested();
            var inv = await uow.SurveyInvitations.FirstOrDefaultAsync(i => i.Id == id && i.Status == SurveyInvitationStatus.Sent && i.ReminderSentAtUtc == null, ct);
            if (inv is null)
                continue;
            try
            {
                if (await SendReminderAsync(inv, setting, domain, tenantId, now, ct))
                    reminded++;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception ex)
            {
                inv.ReminderDueAtUtc = null; // never loop on a reminder that cannot be sent
                logger.LogError(ex, "Survey reminder of invitation {InvitationId} (tenant {TenantId}) failed unexpectedly", inv.Id, tenantId);
                await SaveAsync(tenantId, ct);
            }
        }
        return new SurveyDispatchSummary(sent, failed, cancelled, expired, reminded);
    }

    private enum Outcome { Sent, Failed, Cancelled, Deferred }

    private async Task<Outcome> SendInitialAsync(SurveyInvitation inv, SurveySetting setting, string domain, int tenantId, DateTime now, CancellationToken ct)
    {
        var eligibility = await CheckAsync(inv, ct);
        if (eligibility.CancelReason is not null)
        {
            inv.Status = SurveyInvitationStatus.Cancelled;
            inv.CancelledAtUtc = now;
            inv.StatusReason = eligibility.CancelReason;
            await SaveAsync(tenantId, ct);
            return Outcome.Cancelled;
        }
        if (eligibility.BlockReason is not null)
        {
            inv.Status = SurveyInvitationStatus.Failed;
            inv.StatusReason = eligibility.BlockReason;
            inv.NextAttemptAtUtc = null;
            await SaveAsync(tenantId, ct);
            return Outcome.Failed;
        }
        if (!tokens.IsAvailable)
            return Defer(inv, "کلید رمزنگاری لینک نظرسنجی تنظیم نشده است");

        var token = tokens.Create();
        var url = SurveyLinkBuilder.Build(options.Value, domain, token.Value);
        if (url is null)
            return Defer(inv, "آدرس عمومی (https) برای لینک نظرسنجی تنظیم نشده است");

        // Claim first (RowVersion): a second worker's identical claim fails with a concurrency error and skips the row.
        inv.Status = SurveyInvitationStatus.Queued;
        inv.AttemptCount++;
        inv.NextAttemptAtUtc = now.AddMinutes(10);
        inv.TokenHash = token.Hash;
        inv.TokenProtected = token.Protected;
        // Set with the token: if the provider's answer is lost, the link the customer may have received still works.
        inv.ExpiresAtUtc = now.AddDays(inv.ExpiryDays);
        inv.RecipientMask = SurveyContacts.Mask(eligibility.Mobile);
        var claim = await uow.SaveChangesAsync(ct);
        if (!claim.Success)
        {
            uow.DiscardPendingChanges();
            return Outcome.Deferred;
        }

        var text = SurveyContacts.Render(setting.SmsInitialText, url);
        Studio.Application.Common.Result<SendSmsResult> result;
        try
        {
            result = await sms.SendSmsAsync(tenantId, eligibility.Mobile, text, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            // Provider answer unknown: stays Queued; the sweep above turns it into Failed without resending.
            logger.LogError(ex, "Survey SMS of invitation {InvitationId} (tenant {TenantId}) has an unknown outcome", inv.Id, tenantId);
            return Outcome.Deferred;
        }

        if (result.ErrorType == Studio.Application.Common.ErrorType.OutcomeUnknown)
        {
            // Not resent: the customer may already have the SMS, and the link works until it expires
            // (SurveyPublic.StatusOf). The sweep above marks the row Failed for staff.
            logger.LogWarning("Survey SMS of invitation {InvitationId} (tenant {TenantId}) has an unknown outcome", inv.Id, tenantId);
            return Outcome.Deferred;
        }

        if (result.Success)
        {
            inv.Status = SurveyInvitationStatus.Sent;
            inv.SentAtUtc = now;
            inv.ExpiresAtUtc = now.AddDays(inv.ExpiryDays);
            inv.NextAttemptAtUtc = null;
            inv.LastError = null;
            inv.ProviderMessageId = Truncate(result.Data?.MessageId, 100);
            inv.ReminderDueAtUtc = inv.ReminderEnabled ? now.AddHours(inv.ReminderHours) : null;
            await SaveAsync(tenantId, ct);
            return Outcome.Sent;
        }

        // Definite provider refusal: bounded retries, then Failed. The token is dropped so no link exists for an unsent SMS.
        inv.LastError = Truncate(result.Message, 300);
        inv.TokenHash = null;
        inv.TokenProtected = null;
        inv.ExpiresAtUtc = null;
        if (inv.AttemptCount >= MaxAttempts)
        {
            inv.Status = SurveyInvitationStatus.Failed;
            inv.StatusReason = "ارسال پیامک ناموفق بود";
            inv.NextAttemptAtUtc = null;
            await SaveAsync(tenantId, ct);
            return Outcome.Failed;
        }
        inv.Status = SurveyInvitationStatus.Scheduled;
        inv.NextAttemptAtUtc = now + Backoff[Math.Min(inv.AttemptCount - 1, Backoff.Length - 1)];
        await SaveAsync(tenantId, ct);
        return Outcome.Deferred;
    }

    private Outcome Defer(SurveyInvitation inv, string reason)
    {
        inv.LastError = reason;
        inv.NextAttemptAtUtc = DateTime.UtcNow.AddMinutes(15);
        logger.LogWarning("Survey dispatch deferred for invitation {InvitationId}: {Reason}", inv.Id, reason);
        return Outcome.Deferred;
    }

    private async Task<bool> SendReminderAsync(SurveyInvitation inv, SurveySetting setting, string domain, int tenantId, DateTime now, CancellationToken ct)
    {
        // Same link, at most once, only while unanswered/unexpired and the feature and reminders are on.
        if (!setting.Reminder || !inv.ReminderEnabled || inv.ExpiresAtUtc <= now || inv.TokenProtected is null || !tokens.IsAvailable)
        {
            inv.ReminderDueAtUtc = null;
            await SaveAsync(tenantId, ct);
            return false;
        }
        var eligibility = await CheckAsync(inv, ct);
        if (eligibility.CancelReason is not null || eligibility.BlockReason is not null)
        {
            inv.ReminderDueAtUtc = null;
            await SaveAsync(tenantId, ct);
            return false;
        }
        var url = SurveyLinkBuilder.Build(options.Value, domain, tokens.Reveal(inv.TokenProtected));
        if (url is null)
        {
            inv.ReminderDueAtUtc = null;
            await SaveAsync(tenantId, ct);
            return false;
        }

        // Mark before sending: a lost answer must never turn into a second reminder.
        inv.ReminderAttemptCount++;
        inv.ReminderDueAtUtc = null;
        inv.ReminderSentAtUtc = now;
        var claim = await uow.SaveChangesAsync(ct);
        if (!claim.Success)
        {
            uow.DiscardPendingChanges();
            return false;
        }
        var result = await sms.SendSmsAsync(tenantId, eligibility.Mobile, SurveyContacts.Render(setting.SmsReminderText, url), ct);
        if (!result.Success)
        {
            inv.LastError = Truncate("یادآوری: " + result.Message, 300);
            inv.ReminderSentAtUtc = null;
            await SaveAsync(tenantId, ct);
            return false;
        }
        return true;
    }

    private sealed record Eligibility(string Mobile, string CancelReason, string BlockReason);

    /// <summary>Re-checks everything that can change between creation and sending.</summary>
    private async Task<Eligibility> CheckAsync(SurveyInvitation inv, CancellationToken ct)
    {
        var project = await uow.Projects.AsNoTracking().Where(p => p.Id == inv.ProjectId)
            .Select(p => new
            {
                p.IsFailed,
                MotherMobile = p.Family.Mother.Mobile, MotherOptOut = (bool?)p.Family.Mother.SurveyOptOut,
                FatherMobile = p.Family.Father.Mobile, FatherOptOut = (bool?)p.Family.Father.SurveyOptOut
            }).FirstOrDefaultAsync(ct);
        if (project is null)
            return new Eligibility(null, "پروژه یافت نشد", null);
        if (project.IsFailed)
            return new Eligibility(null, "پروژه ناموفق/لغو شد", null);

        var role = inv.ApprovedReceiver ?? (inv.Receiver == SurveyReceiver.Manual ? null : inv.Receiver);
        if (role is null)
            return new Eligibility(null, null, "گیرنده پیامک انتخاب نشده است");

        var (raw, optOut) = role == SurveyReceiver.Mother ? (project.MotherMobile, project.MotherOptOut) : (project.FatherMobile, project.FatherOptOut);
        if (optOut == true)
            return new Eligibility(null, null, "گیرنده دریافت پیامک نظرسنجی را غیرفعال کرده است");
        var mobile = SurveyContacts.NormalizeMobile(raw);
        // Never fall back to the other parent: a missing number is a visible blocked state.
        return mobile is null
            ? new Eligibility(null, null, "شمارهٔ موبایل گیرنده انتخاب‌شده ثبت نشده یا نامعتبر است")
            : new Eligibility(mobile, null, null);
    }

    private async Task SaveAsync(int tenantId, CancellationToken ct)
    {
        var save = await uow.SaveChangesAsync(ct);
        if (!save.Success)
            logger.LogWarning("Survey state of tenant {TenantId} could not be saved: {Message}", tenantId, save.Message);
    }

    private static string Truncate(string text, int max) => text is null || text.Length <= max ? text : text[..max];
}
