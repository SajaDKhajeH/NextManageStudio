using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Features.SupportTickets;

// Platform-admin use cases; the controller restricts them to the PlatformAdmin policy.

/// <param name="NewCount">New error reports or, for the questions list, questions that wait for an answer.</param>
public sealed record SupportTicketPage(List<SupportTicketRow> Items, int TotalCount, int NewCount, int PageIndex, int PageSize);

public sealed record GetSupportTicketsQuery(int? TenantId, SupportTicketStatus? Status, SupportSeverity? Severity,
    int PageIndex = 0, int PageSize = 20, SupportTicketKind? Kind = null, bool? AwaitingSupport = null)
    : IRequest<Result<SupportTicketPage>>;

public sealed class GetSupportTicketsQueryHandler(ISupportTicketStore store)
    : IRequestHandler<GetSupportTicketsQuery, Result<SupportTicketPage>>
{
    public async Task<Result<SupportTicketPage>> Handle(GetSupportTicketsQuery request, CancellationToken ct)
    {
        var index = Math.Clamp(request.PageIndex, 0, 100_000);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var (items, total, newCount) = await store.SearchAllTenantsAsync(
            new SupportTicketFilter(request.TenantId, request.Status, request.Severity, index, size, request.Kind,
                request.AwaitingSupport), ct);
        return Result<SupportTicketPage>.Ok(new SupportTicketPage(items, total, newCount, index, size));
    }
}

public sealed record GetSupportTicketQuery(long Id) : IRequest<Result<SupportTicketDetail>>;

public sealed class GetSupportTicketQueryHandler(ISupportTicketStore store)
    : IRequestHandler<GetSupportTicketQuery, Result<SupportTicketDetail>>
{
    public async Task<Result<SupportTicketDetail>> Handle(GetSupportTicketQuery request, CancellationToken ct)
        => await store.GetDetailAnyTenantAsync(request.Id, ct) is { } detail
            ? Result<SupportTicketDetail>.Ok(detail)
            : Result<SupportTicketDetail>.NotFound("گزارش یافت نشد");
}

public sealed record SupportAttachmentFile(string ContentType, byte[] Content);

public sealed record GetSupportAttachmentQuery(long Id) : IRequest<SupportAttachmentFile>;

public sealed class GetSupportAttachmentQueryHandler(ISupportTicketStore store)
    : IRequestHandler<GetSupportAttachmentQuery, SupportAttachmentFile>
{
    public async Task<SupportAttachmentFile> Handle(GetSupportAttachmentQuery request, CancellationToken ct)
        => await store.GetAttachmentAnyTenantAsync(request.Id, ct) is { } file
            ? new SupportAttachmentFile(file.ContentType, file.Content)
            : null;
}

public sealed record SetSupportTicketStatusCommand(long Id, SupportTicketStatus Status, string Note, string ChangedBy = null)
    : IRequest<Result>;

public sealed class SetSupportTicketStatusCommandHandler(IStudioUnitOfWork uow, ISupportTicketStore store, TimeProvider time)
    : IRequestHandler<SetSupportTicketStatusCommand, Result>
{
    public async Task<Result> Handle(SetSupportTicketStatusCommand request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Status))
            return Result.Invalid("وضعیت نامعتبر است");
        var note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        if (note == null && SupportTicketRules.NeedsNote(request.Status))
            return Result.Invalid("برای «رد شد» یا «تکراری» توضیح لازم است");
        if (note?.Length > SupportTicket.NoteMaxLength)
            return Result.Invalid("توضیح بیش از حد طولانی است");

        var ticket = await store.FindAnyTenantAsync(request.Id, ct);
        if (ticket == null)
            return Result.NotFound("گزارش یافت نشد");

        // The admin is signed in on one studio's domain; the write belongs to the report's studio.
        uow.UseTenant(ticket.TenantId);
        var now = time.GetUtcNow().UtcDateTime;
        if (ticket.Status != request.Status || ticket.StatusNote != note)
            ticket.SupportRevision++;
        ticket.AwaitingSupport = false;
        ticket.ClosedUtc = SupportTicketRules.IsClosed(request.Status) ? ticket.ClosedUtc ?? now : null;
        ticket.Status = request.Status;
        ticket.StatusNote = note;
        ticket.StatusChangedUtc = now;
        ticket.StatusChangedBy = SupportTicketRules.Limit(request.ChangedBy, SupportTicket.NameMaxLength);

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("وضعیت ثبت شد") : saved;
    }
}

public sealed record SupportNotificationSettingDto(SupportNotificationChannel Channel, string TelegramChatId,
    string EitaaChatId, bool TelegramConfigured, bool EitaaConfigured, bool ReportingEnabled);

public sealed record GetSupportNotificationSettingQuery : IRequest<Result<SupportNotificationSettingDto>>;

public sealed class GetSupportNotificationSettingQueryHandler(ISupportTicketStore store, IEnumerable<ISupportNotifier> notifiers,
    IOptionsMonitor<SupportTicketOptions> options)
    : IRequestHandler<GetSupportNotificationSettingQuery, Result<SupportNotificationSettingDto>>
{
    public async Task<Result<SupportNotificationSettingDto>> Handle(GetSupportNotificationSettingQuery request, CancellationToken ct)
    {
        var setting = await store.GetSettingAsync(ct) ?? new SupportNotificationSetting();
        bool Configured(SupportNotificationChannel c) => notifiers.Any(x => x.Channel == c && x.IsConfigured);
        return Result<SupportNotificationSettingDto>.Ok(new SupportNotificationSettingDto(
            setting.Channel, setting.TelegramChatId, setting.EitaaChatId,
            Configured(SupportNotificationChannel.Telegram), Configured(SupportNotificationChannel.Eitaa),
            options.CurrentValue.Enabled));
    }
}

/// <summary>A numeric chat id (groups are negative) or a channel name, with or without <c>@</c>.</summary>
public static partial class SupportChatId
{
    [GeneratedRegex(@"^(@[A-Za-z0-9_]{3,63}|-?[A-Za-z0-9_]{3,63})$")]
    private static partial Regex Pattern();

    public static bool IsValid(string value) => value != null && Pattern().IsMatch(value);
}

public sealed record SaveSupportNotificationSettingCommand(SupportNotificationChannel Channel, string TelegramChatId,
    string EitaaChatId, string ChangedBy = null) : IRequest<Result>;

public sealed class SaveSupportNotificationSettingCommandHandler(IStudioUnitOfWork uow, ISupportTicketStore store,
    IEnumerable<ISupportNotifier> notifiers, TimeProvider time)
    : IRequestHandler<SaveSupportNotificationSettingCommand, Result>
{
    public async Task<Result> Handle(SaveSupportNotificationSettingCommand request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Channel))
            return Result.Invalid("کانال نامعتبر است");
        var telegram = string.IsNullOrWhiteSpace(request.TelegramChatId) ? null : request.TelegramChatId.Trim();
        var eitaa = string.IsNullOrWhiteSpace(request.EitaaChatId) ? null : request.EitaaChatId.Trim();
        if ((telegram != null && !SupportChatId.IsValid(telegram)) || (eitaa != null && !SupportChatId.IsValid(eitaa)))
            return Result.Invalid("شناسه‌ی مقصد نامعتبر است (عدد گفتگو یا ‎@نام کانال)");

        if (request.Channel != SupportNotificationChannel.Off)
        {
            if (!notifiers.Any(x => x.Channel == request.Channel && x.IsConfigured))
                return Result.Invalid("توکن این کانال در تنظیمات سرور ثبت نشده است");
            if ((request.Channel == SupportNotificationChannel.Telegram ? telegram : eitaa) == null)
                return Result.Invalid("شناسه‌ی مقصد این کانال را وارد کنید");
        }

        var now = time.GetUtcNow().UtcDateTime;
        var setting = await store.GetSettingAsync(ct);
        if (setting == null)
        {
            setting = new SupportNotificationSetting();
            store.AddSetting(setting);
        }
        setting.Channel = request.Channel;
        setting.TelegramChatId = telegram;
        setting.EitaaChatId = eitaa;
        setting.UpdatedBy = SupportTicketRules.Limit(request.ChangedBy, SupportTicket.NameMaxLength);
        setting.UpdatedUtc = now;

        // Whatever is still waiting goes to the new destination straight away.
        foreach (var notice in await store.GetPendingNoticesAllTenantsAsync(ct))
        {
            notice.Attempts = 0;
            notice.NextAttemptUtc = now;
        }

        // Notices belong to different studios, so this save is a system-scope write.
        uow.UseTenant(0);
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("تنظیم اطلاع‌رسانی ذخیره شد") : saved;
    }
}

public sealed record TestSupportNotificationCommand(SupportNotificationChannel Channel, string ChatId) : IRequest<Result>;

public sealed class TestSupportNotificationCommandHandler(IEnumerable<ISupportNotifier> notifiers)
    : IRequestHandler<TestSupportNotificationCommand, Result>
{
    public async Task<Result> Handle(TestSupportNotificationCommand request, CancellationToken ct)
    {
        var notifier = notifiers.FirstOrDefault(x => x.Channel == request.Channel);
        if (notifier == null)
            return Result.Invalid("کانال نامعتبر است");
        if (!notifier.IsConfigured)
            return Result.Invalid("توکن این کانال در تنظیمات سرور ثبت نشده است");
        var chatId = request.ChatId?.Trim();
        if (!SupportChatId.IsValid(chatId))
            return Result.Invalid("شناسه‌ی مقصد را درست وارد کنید");

        var error = await notifier.SendAsync(chatId, "پیام آزمایشی سامانه‌ی گزارش خطا", ct);
        return error == null ? Result.Ok("پیام آزمایشی ارسال شد") : Result.Failed("ارسال نشد: " + error);
    }
}
