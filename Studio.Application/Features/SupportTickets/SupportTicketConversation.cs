using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;
using Microsoft.Extensions.Options;

namespace Studio.Application.Features.SupportTickets;

// Staff use cases are scoped by the tenant filter and, for the reporter, by the user id from the token.

public sealed record SupportThreadPage(List<SupportThreadRow> Items, int TotalCount, int PageIndex, int PageSize);

/// <param name="WholeStudio">Every report of the studio; the controller allows it to its Admin only.</param>
public sealed record GetSupportThreadsQuery(bool WholeStudio, int PageIndex = 0, int PageSize = 20)
    : IRequest<Result<SupportThreadPage>>;

public sealed class GetSupportThreadsQueryHandler(ISupportTicketStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetSupportThreadsQuery, Result<SupportThreadPage>>
{
    public async Task<Result<SupportThreadPage>> Handle(GetSupportThreadsQuery request, CancellationToken ct)
    {
        var index = Math.Clamp(request.PageIndex, 0, 100_000);
        var size = Math.Clamp(request.PageSize, 1, 100);
        var (items, total) = await store.ListAsync(request.WholeStudio ? null : currentUser.UserId, index, size, ct);
        return Result<SupportThreadPage>.Ok(new SupportThreadPage(items, total, index, size));
    }
}

public sealed record GetSupportThreadQuery(long Id, bool WholeStudio) : IRequest<Result<SupportThread>>;

public sealed class GetSupportThreadQueryHandler(ISupportTicketStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetSupportThreadQuery, Result<SupportThread>>
{
    public async Task<Result<SupportThread>> Handle(GetSupportThreadQuery request, CancellationToken ct)
        => await store.GetThreadAsync(request.Id, request.WholeStudio ? null : currentUser.UserId, ct) is { } thread
            ? Result<SupportThread>.Ok(thread)
            : Result<SupportThread>.NotFound("گزارش یافت نشد");
}

public sealed record GetSupportUnreadCountQuery : IRequest<Result<int>>;

public sealed class GetSupportUnreadCountQueryHandler(ISupportTicketStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetSupportUnreadCountQuery, Result<int>>
{
    public async Task<Result<int>> Handle(GetSupportUnreadCountQuery request, CancellationToken ct)
        => Result<int>.Ok(await store.CountUnreadAsync(currentUser.UserId, ct));
}

public sealed record GetOwnSupportAttachmentQuery(long Id) : IRequest<SupportAttachmentFile>;

public sealed class GetOwnSupportAttachmentQueryHandler(ISupportTicketStore store, ICurrentUserService currentUser)
    : IRequestHandler<GetOwnSupportAttachmentQuery, SupportAttachmentFile>
{
    public async Task<SupportAttachmentFile> Handle(GetOwnSupportAttachmentQuery request, CancellationToken ct)
        => await store.GetOwnAttachmentAsync(request.Id, currentUser.UserId, ct) is { } file
            ? new SupportAttachmentFile(file.ContentType, file.Content)
            : null;
}

/// <param name="Revision">The revision the reporter actually saw, so a newer answer stays unread.</param>
public sealed record MarkSupportReadCommand(long Id, int Revision) : IRequest<Result>;

public sealed class MarkSupportReadCommandHandler(IStudioUnitOfWork uow, ISupportTicketStore store,
    ICurrentUserService currentUser)
    : IRequestHandler<MarkSupportReadCommand, Result>
{
    public async Task<Result> Handle(MarkSupportReadCommand request, CancellationToken ct)
    {
        if (currentUser.ImpersonatorUserName != null)
            return Result.Forbidden("در نشست پشتیبانی پاسخ‌ها خوانده‌شده نمی‌شوند");
        var ticket = await store.FindOwnAsync(request.Id, currentUser.UserId, ct);
        if (ticket == null)
            return Result.NotFound("گزارش یافت نشد");

        var seen = Math.Min(request.Revision, ticket.SupportRevision);
        if (seen <= ticket.ReporterSeenRevision)
            return Result.Ok();
        ticket.ReporterSeenRevision = seen;
        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok() : saved;
    }
}

internal static class SupportReply
{
    public static string Validate(string text, Guid clientRequestId)
    {
        if (string.IsNullOrWhiteSpace(text))
            return "متن پیام را بنویسید";
        if (text.Trim().Length > SupportTicket.TextMaxLength)
            return "متن پیام بیش از حد طولانی است";
        return clientRequestId == Guid.Empty ? "درخواست نامعتبر است؛ صفحه را تازه کنید" : null;
    }

    /// <summary>One lock per report, so replies to it are applied one at a time.</summary>
    public static string Lock(long ticketId) => $"support-ticket-thread:{ticketId}";

    /// <summary>Adds the platform team's message. The caller holds <see cref="Lock"/> and has set the report's tenant.</summary>
    public static void AddFromSupport(ISupportTicketStore store, SupportTicket ticket, string text, bool isInternal,
        Guid clientRequestId, string sentBy, DateTime utcNow)
    {
        store.AddMessage(new SupportTicketMessage
        {
            TenantId = ticket.TenantId,
            SupportTicketId = ticket.Id,
            ClientRequestId = clientRequestId,
            Sender = SupportSender.Support,
            SenderName = SupportTicketRules.Limit(sentBy, SupportTicket.NameMaxLength),
            Text = text.Trim(),
            IsInternal = isInternal,
            CreatedUtc = utcNow
        });
        if (isInternal)
            return;
        ticket.SupportRevision++;
        ticket.AwaitingSupport = false;
    }
}

public sealed record ReplyToSupportTicketCommand(long Id, string Text, Guid ClientRequestId) : IRequest<Result>;

public sealed class ReplyToSupportTicketCommandHandler(
    IStudioUnitOfWork uow,
    ISupportTicketStore store,
    ICurrentUserService currentUser,
    ICurrentTenantService tenant,
    IOptionsMonitor<SupportTicketOptions> options,
    TimeProvider time)
    : IRequestHandler<ReplyToSupportTicketCommand, Result>
{
    public async Task<Result> Handle(ReplyToSupportTicketCommand request, CancellationToken ct)
    {
        var settings = options.CurrentValue;
        if (!settings.Enabled)
            return Result.Forbidden("ثبت گزارش خطا فعال نیست");
        if (currentUser.ImpersonatorUserName != null)
            return Result.Forbidden("در نشست پشتیبانی پاسخ ثبت نمی‌شود");
        if (SupportReply.Validate(request.Text, request.ClientRequestId) is { } invalid)
            return Result.Invalid(invalid);

        var userId = currentUser.UserId;
        var tenantId = tenant.CurrentTenant.TenantId;
        var name = await currentUser.GetFullNameAsync(ct);

        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"support-ticket:{tenantId}:{userId}", tct);
            await uow.AcquireExclusiveLockAsync(SupportReply.Lock(request.Id), tct);

            var ticket = await store.FindOwnAsync(request.Id, userId, tct);
            if (ticket == null)
                return Result.NotFound("گزارش یافت نشد");
            if (await store.MessageExistsAnyTenantAsync(ticket.TenantId, ticket.Id, request.ClientRequestId, tct))
                return Result.Ok("پیام ثبت شد");
            if (SupportTicketRules.IsClosed(ticket.Status))
                return Result.Conflict(ticket.Kind == SupportTicketKind.Question
                    ? "این سوال بسته شده است؛ اگر هنوز جواب نگرفته‌اید سوال تازه بفرستید"
                    : "این گزارش بسته شده است؛ اگر مشکل ادامه دارد گزارش تازه بفرستید");

            var now = time.GetUtcNow().UtcDateTime;
            if (await store.CountRepliesByUserSinceAsync(userId, now.AddMinutes(-10), tct) >= settings.RepliesPerUserPer10Minutes)
                return Result.Conflict("تعداد پیام‌های شما زیاد است؛ چند دقیقه‌ی دیگر دوباره تلاش کنید");

            store.AddMessage(new SupportTicketMessage
            {
                SupportTicketId = ticket.Id,
                ClientRequestId = request.ClientRequestId,
                Sender = SupportSender.Reporter,
                SenderUserId = userId,
                SenderName = SupportTicketRules.Limit(name, SupportTicket.NameMaxLength),
                Text = request.Text.Trim(),
                CreatedUtc = now
            });
            ticket.AwaitingSupport = true;
            if (ticket.Status == SupportTicketStatus.NeedInfo)
                ticket.Status = SupportTicketStatus.InReview;

            var saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result.Ok("پیام ثبت شد") : saved;
        }, ct);
    }
}

/// <summary>Platform admin only. An internal note changes nothing the studio can see.</summary>
public sealed record ReplyAsSupportCommand(long Id, string Text, bool IsInternal, Guid ClientRequestId, string SentBy = null)
    : IRequest<Result>;

public sealed class ReplyAsSupportCommandHandler(IStudioUnitOfWork uow, ISupportTicketStore store, TimeProvider time)
    : IRequestHandler<ReplyAsSupportCommand, Result>
{
    public async Task<Result> Handle(ReplyAsSupportCommand request, CancellationToken ct)
    {
        if (SupportReply.Validate(request.Text, request.ClientRequestId) is { } invalid)
            return Result.Invalid(invalid);

        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync(SupportReply.Lock(request.Id), tct);

            var ticket = await store.FindAnyTenantAsync(request.Id, tct);
            if (ticket == null)
                return Result.NotFound("گزارش یافت نشد");

            // The admin is signed in on one studio's domain; the write belongs to the report's studio.
            uow.UseTenant(ticket.TenantId);
            if (await store.MessageExistsAnyTenantAsync(ticket.TenantId, ticket.Id, request.ClientRequestId, tct))
                return Result.Ok("پیام ثبت شد");

            SupportReply.AddFromSupport(store, ticket, request.Text, request.IsInternal, request.ClientRequestId, request.SentBy,
                time.GetUtcNow().UtcDateTime);

            var saved = await uow.SaveChangesAsync(tct);
            return saved.Success ? Result.Ok(request.IsInternal ? "یادداشت داخلی ثبت شد" : "پاسخ ارسال شد") : saved;
        }, ct);
    }
}
