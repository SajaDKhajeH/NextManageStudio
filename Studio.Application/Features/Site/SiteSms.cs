using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site;

/// <summary>The messages the website sends itself. Keys are stored in the outbox and shown to the admin in the settings page.</summary>
public static class SiteSmsKinds
{
    public const string ReceiptReceived = "receipt-received";
    public const string Booked = "booked";
    public const string NewRequest = "new-request";
    public const string Rejected = "rejected";
}

public sealed record SiteSmsDefinition(string Kind, string Title, string Audience, string DefaultText, string[] Placeholders);

public static class SiteSmsCatalog
{
    public const int MaxTextLength = 500;
    public const int MaxStaffNumbers = 5;

    private static readonly string[] Common = ["نام", "آتلیه", "تاریخ نوبت", "ساعت نوبت", "کد پیگیری", "موضوع"];

    public static readonly IReadOnlyList<SiteSmsDefinition> All =
    [
        new(SiteSmsKinds.ReceiptReceived, "رسید دریافت شد", "مشتری",
            "سلام {{نام}} عزیز، رسید شما برای نوبت {{تاریخ نوبت}} ساعت {{ساعت نوبت}} دریافت شد و پس از بررسی نتیجه اعلام می‌شود. کد پیگیری: {{کد پیگیری}} - {{آتلیه}}", Common),
        new(SiteSmsKinds.Booked, "نوبت ثبت شد (بدون پرداخت)", "مشتری",
            "سلام {{نام}} عزیز، نوبت شما در تاریخ {{تاریخ نوبت}} ساعت {{ساعت نوبت}} ثبت شد. کد پیگیری: {{کد پیگیری}} - {{آتلیه}}", Common),
        new(SiteSmsKinds.NewRequest, "درخواست جدید از وب‌سایت", "شماره‌های گیرنده",
            "درخواست جدید وب‌سایت: {{نام}} ({{موبایل}}) برای {{موضوع}} در {{تاریخ نوبت}} ساعت {{ساعت نوبت}}. کد: {{کد پیگیری}}", [.. Common, "موبایل"]),
        new(SiteSmsKinds.Rejected, "رد رسید", "مشتری",
            "سلام {{نام}} عزیز، رسید شما برای نوبت {{تاریخ نوبت}} ساعت {{ساعت نوبت}} تأیید نشد و نوبت لغو شد. {{علت}} برای هماهنگی با {{آتلیه}} تماس بگیرید.", [.. Common, "علت"])
    ];

    public static SiteSmsDefinition Find(string kind) => All.FirstOrDefault(x => x.Kind == kind);

    public static string StoredText(SiteProfile p, string kind) => kind switch
    {
        SiteSmsKinds.ReceiptReceived => p?.SmsReceiptReceivedText,
        SiteSmsKinds.Booked => p?.SmsBookedText,
        SiteSmsKinds.NewRequest => p?.SmsNewRequestText,
        SiteSmsKinds.Rejected => p?.SmsRejectedText,
        _ => null
    };

    public static void SetStoredText(SiteProfile p, string kind, string value)
    {
        switch (kind)
        {
            case SiteSmsKinds.ReceiptReceived: p.SmsReceiptReceivedText = value; break;
            case SiteSmsKinds.Booked: p.SmsBookedText = value; break;
            case SiteSmsKinds.NewRequest: p.SmsNewRequestText = value; break;
            case SiteSmsKinds.Rejected: p.SmsRejectedText = value; break;
        }
    }

    /// <summary>The text that goes out: the studio's own, the default when none was ever set, or <c>null</c> when switched off (stored as empty).</summary>
    public static string Effective(SiteProfile p, string kind)
    {
        var stored = StoredText(p, kind);
        if (stored is null)
            return Find(kind)?.DefaultText;
        return string.IsNullOrWhiteSpace(stored) ? null : stored.Trim();
    }
}

/// <summary>Pure rules around the website's SMS texts and staff numbers.</summary>
public static class SiteSmsRules
{
    public static string Render(string text, IReadOnlyDictionary<string, string> values)
    {
        var result = text;
        foreach (var (key, value) in values)
            result = result.Replace("{{" + key + "}}", (value ?? "").Trim());
        // A missing optional value (e.g. no reason typed) must not leave double spaces behind.
        while (result.Contains("  "))
            result = result.Replace("  ", " ");
        return result.Trim();
    }

    /// <summary>A text may only use the placeholders its message offers: a typo would otherwise go to a customer as «{{نمام}}».</summary>
    public static Result CheckText(string kind, string text)
    {
        var definition = SiteSmsCatalog.Find(kind);
        if (definition is null)
            return Result.Invalid("نوع پیامک معتبر نیست");
        if (text is null)
            return Result.Ok();
        if (text.Length > SiteSmsCatalog.MaxTextLength)
            return Result.Invalid($"متن «{definition.Title}» حداکثر {SiteSmsCatalog.MaxTextLength} حرف می‌شود");
        var rest = text;
        var open = rest.IndexOf("{{", StringComparison.Ordinal);
        while (open >= 0)
        {
            var close = rest.IndexOf("}}", open + 2, StringComparison.Ordinal);
            if (close < 0)
                return Result.Invalid($"در متن «{definition.Title}» یک «{{{{» بسته نشده است");
            var name = rest[(open + 2)..close];
            if (!definition.Placeholders.Contains(name))
                return Result.Invalid($"در متن «{definition.Title}» عبارت «{{{{{name}}}}}» شناخته‌شده نیست");
            rest = rest[(close + 2)..];
            open = rest.IndexOf("{{", StringComparison.Ordinal);
        }
        return Result.Ok();
    }

    /// <summary>Staff numbers separated by comma, space or line: the valid ones in canonical form, without duplicates, and the ones refused.</summary>
    public static (List<string> Valid, List<string> Invalid) ParseNumbers(string raw)
    {
        var valid = new List<string>();
        var invalid = new List<string>();
        var parts = (raw ?? "").Split([',', '،', ';', '؛', ' ', '\n', '\r', '\t'], StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            var mobile = part.NormalizeMobile();
            if (mobile is null)
                invalid.Add(part);
            else if (!valid.Contains(mobile))
                valid.Add(mobile);
        }
        return (valid, invalid);
    }

    public static Result CheckNumbers(string raw)
    {
        var (valid, invalid) = ParseNumbers(raw);
        if (invalid.Count > 0)
            return Result.Invalid("شماره موبایل معتبر نیست: " + string.Join("، ", invalid));
        return valid.Count > SiteSmsCatalog.MaxStaffNumbers ? Result.Invalid($"حداکثر {SiteSmsCatalog.MaxStaffNumbers} شماره می‌شود") : Result.Ok();
    }

    /// <summary>Failed sends wait longer each time: 2, 4, 6, 8 minutes.</summary>
    public static bool IsDue(DateTime? lastAttemptUtc, int attempts, DateTime utcNow)
        => attempts == 0 || lastAttemptUtc is null || lastAttemptUtc.Value.AddMinutes(2 * attempts) <= utcNow;
}

public enum SiteSmsEvent { SubmittedNoPayment, SubmittedWithReceipt, GatewayPaid, ReceiptRejected }

/// <summary>Who gets what for each thing that happens to a request; pure so the table of the plan is a test.</summary>
public static class SiteSmsPlan
{
    public sealed record Item(string Kind, bool ToStaff);

    public static IReadOnlyList<Item> For(SiteSmsEvent e) => e switch
    {
        SiteSmsEvent.SubmittedNoPayment => [new(SiteSmsKinds.Booked, false), new(SiteSmsKinds.NewRequest, true)],
        SiteSmsEvent.SubmittedWithReceipt => [new(SiteSmsKinds.ReceiptReceived, false), new(SiteSmsKinds.NewRequest, true)],
        // The customer already gets the studio's own «قطعی شدن نوبت» once the deposit lands; only staff need telling.
        SiteSmsEvent.GatewayPaid => [new(SiteSmsKinds.NewRequest, true)],
        SiteSmsEvent.ReceiptRejected => [new(SiteSmsKinds.Rejected, false)],
        _ => []
    };
}

public sealed record SiteSmsContext(BookingRequest Request, string CustomerName, string StudioName, string Topic, string Reason = null);

public static class SiteSmsStager
{
    /// <summary>Name, studio and topic of a stored request, for events that have no form data at hand.</summary>
    public static async Task<SiteSmsContext> ContextAsync(IStudioUnitOfWork uow, BookingRequest request, CancellationToken ct, string reason = null)
    {
        string name = "";
        try
        {
            using var doc = System.Text.Json.JsonDocument.Parse(request.PeopleJson ?? "{}");
            if (doc.RootElement.TryGetProperty("parent", out var parent) && parent.TryGetProperty("firstName", out var first) || doc.RootElement.TryGetProperty("parent", out parent) && parent.TryGetProperty("FirstName", out first))
                name = first.GetString() ?? "";
        }
        catch (System.Text.Json.JsonException) { }
        var studio = await uow.Tenants.AsNoTracking().Where(x => x.Id == request.TenantId).Select(x => x.BusinessName ?? x.FullName).FirstOrDefaultAsync(ct);
        var topic = await uow.Items.AsNoTracking().Where(x => x.Id == request.PhotoTopicId).Select(x => x.Title).FirstOrDefaultAsync(ct);
        return new SiteSmsContext(request, name, studio ?? "", topic ?? "", reason);
    }

    /// <summary>
    /// Adds the outbox rows for an event to the caller's unit of work (the caller saves in its own transaction). Messages that are
    /// switched off, have no valid recipient or were already staged for the same request, kind and number add nothing.
    /// </summary>
    public static async Task StageAsync(IStudioUnitOfWork uow, SiteProfile profile, SiteSmsEvent e, SiteSmsContext c, DateTime utcNow, CancellationToken ct)
    {
        var staff = SiteSmsRules.ParseNumbers(profile?.StaffSmsNumbers).Valid;
        var values = new Dictionary<string, string>
        {
            ["نام"] = c.CustomerName, ["آتلیه"] = c.StudioName, ["تاریخ نوبت"] = c.Request.Date, ["ساعت نوبت"] = c.Request.Time.ToString(@"hh\:mm"),
            ["کد پیگیری"] = c.Request.PublicCode, ["موضوع"] = c.Topic, ["موبایل"] = c.Request.Mobile, ["علت"] = c.Reason
        };
        foreach (var item in SiteSmsPlan.For(e))
        {
            var template = SiteSmsCatalog.Effective(profile, item.Kind);
            if (template is null)
                continue;
            var text = SiteSmsRules.Render(template, values);
            var recipients = item.ToStaff ? staff : [c.Request.Mobile];
            foreach (var mobile in recipients)
            {
                if (await uow.SiteSmsOutbox.AnyAsync(x => x.BookingRequestId == c.Request.Id && x.Kind == item.Kind && x.Mobile == mobile, ct))
                    continue;
                uow.SiteSmsOutbox.Add(new SiteSmsOutbox
                {
                    TenantId = c.Request.TenantId, BookingRequestId = c.Request.Id, Kind = item.Kind, Mobile = mobile, Text = text, CreatedUtc = utcNow
                });
            }
        }
    }
}

/// <summary>Sends one outbox row. Called by the background job as the row's studio; a failure is recorded and retried later, never thrown at a customer.</summary>
public record DeliverSiteSmsCommand(long Id) : IRequest<Result<bool>>;

public class DeliverSiteSmsCommandHandler(IStudioUnitOfWork uow, ISmsSender sender, TimeProvider time,
    Microsoft.Extensions.Logging.ILogger<DeliverSiteSmsCommandHandler> logger) : IRequestHandler<DeliverSiteSmsCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(DeliverSiteSmsCommand c, CancellationToken ct)
    {
        var row = await uow.SiteSmsOutbox.FirstOrDefaultAsync(x => x.Id == c.Id, ct);
        if (row is null || row.SentUtc is not null || row.Canceled)
            return Result<bool>.Ok(false);
        var now = time.GetUtcNow().UtcDateTime;
        if (!SiteSmsRules.IsDue(row.LastAttemptUtc, row.Attempts, now))
            return Result<bool>.Ok(false);

        var status = await uow.BookingRequests.AsNoTracking().Where(x => x.Id == row.BookingRequestId).Select(x => (BookingRequestStatus?)x.Status).FirstOrDefaultAsync(ct);
        // A customer must not be told about a booking that no longer exists; staff are only told about live requests.
        var stale = status is null or BookingRequestStatus.Expired or BookingRequestStatus.Held
                    || row.Kind != SiteSmsKinds.Rejected && row.Kind != SiteSmsKinds.NewRequest && status == BookingRequestStatus.Rejected;
        if (stale)
        {
            row.Canceled = true;
            row.LastError = "درخواست دیگر معتبر نیست";
            await uow.SaveChangesAsync(ct);
            return Result<bool>.Ok(false);
        }

        // Counted before sending: a crash in between can repeat a message, never lose the count of tries.
        row.Attempts++;
        row.LastAttemptUtc = now;
        var counted = await uow.SaveChangesAsync(ct);
        if (!counted.Success)
            return Result<bool>.Failed(counted.Message);

        var sent = await sender.SendSmsAsync(row.TenantId, row.Mobile, row.Text, ct);
        if (sent.Success)
            row.SentUtc = now;
        else
        {
            row.LastError = (sent.Message ?? "").Length > 300 ? sent.Message[..300] : sent.Message;
            if (row.Attempts >= SiteSmsOutbox.MaxAttempts)
                row.Canceled = true;
            logger.LogWarning("Website SMS {Kind} of request {RequestId} failed on try {Attempt}", row.Kind, row.BookingRequestId, row.Attempts);
        }
        var saved = await uow.SaveChangesAsync(CancellationToken.None);
        return saved.Success ? Result<bool>.Ok(sent.Success) : Result<bool>.Failed(saved.Message);
    }
}

public sealed record SiteSmsSettingDto(string Kind, string Title, string Audience, string Text, bool Enabled, bool IsDefault, string DefaultText, string[] Placeholders);
public sealed record SiteSmsSettingsDto(List<SiteSmsSettingDto> Messages, string StaffNumbers);
public sealed record SiteSmsSettingInput(string Kind, string Text, bool Enabled);

public record GetSiteSmsSettingsQuery : IRequest<Result<SiteSmsSettingsDto>>;
public record SaveSiteSmsSettingsCommand(List<SiteSmsSettingInput> Messages, string StaffNumbers) : IRequest<Result>;

public class GetSiteSmsSettingsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetSiteSmsSettingsQuery, Result<SiteSmsSettingsDto>>
{
    public async Task<Result<SiteSmsSettingsDto>> Handle(GetSiteSmsSettingsQuery request, CancellationToken ct)
    {
        var profile = await uow.SiteProfiles.AsNoTracking().FirstOrDefaultAsync(ct);
        return Result<SiteSmsSettingsDto>.Ok(new SiteSmsSettingsDto(
            SiteSmsCatalog.All.Select(d =>
            {
                var effective = SiteSmsCatalog.Effective(profile, d.Kind);
                return new SiteSmsSettingDto(d.Kind, d.Title, d.Audience, effective ?? d.DefaultText, effective is not null,
                    SiteSmsCatalog.StoredText(profile, d.Kind) is null, d.DefaultText, d.Placeholders);
            }).ToList(),
            string.Join("\n", SiteSmsRules.ParseNumbers(profile?.StaffSmsNumbers).Valid)));
    }
}

public class SaveSiteSmsSettingsCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<SaveSiteSmsSettingsCommand, Result>
{
    public async Task<Result> Handle(SaveSiteSmsSettingsCommand c, CancellationToken cancellationToken)
    {
        foreach (var m in c.Messages ?? [])
        {
            var check = SiteSmsRules.CheckText(m.Kind, m.Text);
            if (!check.Success)
                return check;
        }
        var numbers = SiteSmsRules.CheckNumbers(c.StaffNumbers);
        if (!numbers.Success)
            return numbers;

        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            await uow.AcquireExclusiveLockAsync("site-payment", ct);
            var profile = await uow.SiteProfiles.FirstOrDefaultAsync(ct);
            if (profile is null)
            {
                profile = new SiteProfile { CreatedAtUtc = DateTime.UtcNow };
                uow.SiteProfiles.Add(profile);
            }
            foreach (var m in c.Messages ?? [])
            {
                var definition = SiteSmsCatalog.Find(m.Kind);
                var text = m.Text?.Trim();
                // Off = empty; on with the default text (or nothing typed) = null, so a later change of the default reaches this studio.
                SiteSmsCatalog.SetStoredText(profile, m.Kind, !m.Enabled ? "" : string.IsNullOrEmpty(text) || text == definition.DefaultText ? null : text);
            }
            profile.StaffSmsNumbers = string.Join(",", SiteSmsRules.ParseNumbers(c.StaffNumbers).Valid);
            profile.UpdatedAtUtc = DateTime.UtcNow;
            var saved = await uow.SaveChangesAsync(ct);
            return saved.Success ? Result.Ok() : saved;
        }, cancellationToken);
    }
}
