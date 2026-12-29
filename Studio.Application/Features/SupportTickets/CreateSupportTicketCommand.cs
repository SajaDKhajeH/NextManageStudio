using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Features.SupportTickets;

public sealed record SupportTicketCreatedDto(long Id, string Code);

/// <summary>A staff member files a report or, from the FAQ, asks a question. Tenant, user and role come from the token, never from the browser.</summary>
public sealed record CreateSupportTicketCommand(
    Guid ClientRequestId,
    string Description,
    string Expected,
    SupportSeverity Severity,
    string PageUrl,
    string AppVersion,
    string UserAgent,
    string Viewport,
    string ContextJson,
    IReadOnlyList<byte[]> Images,
    SupportTicketKind Kind = SupportTicketKind.Report,
    int? ReadFaqItemId = null) : IRequest<Result<SupportTicketCreatedDto>>;

public sealed class CreateSupportTicketCommandHandler(
    IStudioUnitOfWork uow,
    ISupportTicketStore store,
    ICurrentUserService currentUser,
    ICurrentTenantService tenant,
    IOptionsMonitor<SupportTicketOptions> options,
    TimeProvider time,
    ILogger<CreateSupportTicketCommandHandler> logger)
    : IRequestHandler<CreateSupportTicketCommand, Result<SupportTicketCreatedDto>>
{
    public async Task<Result<SupportTicketCreatedDto>> Handle(CreateSupportTicketCommand request, CancellationToken ct)
    {
        var settings = options.CurrentValue;
        var question = request.Kind == SupportTicketKind.Question;
        if (!settings.Enabled)
            return Result<SupportTicketCreatedDto>.Forbidden(question ? "ارسال سوال به پشتیبانی فعال نیست" : "ثبت گزارش خطا فعال نیست");
        if (currentUser.ImpersonatorUserName != null)
            return Result<SupportTicketCreatedDto>.Forbidden(question ? "در نشست پشتیبانی سوال ثبت نمی‌شود" : "در نشست پشتیبانی گزارش ثبت نمی‌شود");

        var description = request.Description?.Trim();
        if (string.IsNullOrEmpty(description))
            return Result<SupportTicketCreatedDto>.Invalid(question ? "سوالتان را بنویسید" : "شرح مشکل را بنویسید");
        if (description.Length > SupportTicket.TextMaxLength || request.Expected?.Length > SupportTicket.TextMaxLength)
            return Result<SupportTicketCreatedDto>.Invalid(question ? "متن سوال بیش از حد طولانی است" : "متن گزارش بیش از حد طولانی است");
        if (!Enum.IsDefined(request.Severity))
            return Result<SupportTicketCreatedDto>.Invalid("شدت مشکل را انتخاب کنید");
        if (request.ClientRequestId == Guid.Empty)
            return Result<SupportTicketCreatedDto>.Invalid("درخواست نامعتبر است؛ صفحه را تازه کنید");

        var images = request.Images ?? [];
        if (images.Count > SupportTicketRules.MaxFiles)
            return Result<SupportTicketCreatedDto>.Invalid($"حداکثر {SupportTicketRules.MaxFiles} تصویر پیوست کنید");
        var attachments = new List<SupportTicketAttachment>();
        foreach (var bytes in images)
        {
            if (bytes.Length > SupportTicketRules.MaxFileBytes)
                return Result<SupportTicketCreatedDto>.Invalid("حجم هر تصویر باید کمتر از ۲ مگابایت باشد");
            var type = SupportTicketRules.ImageContentType(bytes);
            if (type == null)
                return Result<SupportTicketCreatedDto>.Invalid("فقط تصویر PNG، JPEG یا WebP پذیرفته می‌شود");
            attachments.Add(new SupportTicketAttachment { ContentType = type, Size = bytes.Length, Content = bytes });
        }

        var userId = currentUser.UserId;
        var tenantId = tenant.CurrentTenant.TenantId;
        var reporterName = await currentUser.GetFullNameAsync(ct);

        // The lock makes the repeat check and the quota hold under parallel submits.
        return await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"support-ticket:{tenantId}:{userId}", tct);

            if (await store.FindIdByClientRequestAsync(request.ClientRequestId, userId, tct) is { } existing)
                return Created(existing, request.Kind);

            var now = time.GetUtcNow().UtcDateTime;
            if (await store.CountByUserSinceAsync(userId, now.AddMinutes(-10), tct) >= settings.ReportsPerUserPer10Minutes)
                return Result<SupportTicketCreatedDto>.Conflict("تعداد پیام‌های شما زیاد است؛ چند دقیقه‌ی دیگر دوباره تلاش کنید");

            var ticket = new SupportTicket
            {
                ClientRequestId = request.ClientRequestId,
                Kind = request.Kind,
                ReadFaqItemId = question ? request.ReadFaqItemId : null,
                AwaitingSupport = question,
                CreatedUtc = now,
                ReporterName = SupportTicketRules.Limit(reporterName, SupportTicket.NameMaxLength),
                ReporterRole = currentUser.Role.ToString(),
                Description = description,
                Expected = string.IsNullOrWhiteSpace(request.Expected) ? null : request.Expected.Trim(),
                Severity = request.Severity,
                Status = SupportTicketStatus.New,
                PageUrl = SupportTicketRules.CleanPath(request.PageUrl),
                AppVersion = SupportTicketRules.Limit(request.AppVersion, SupportTicket.AppVersionMaxLength),
                UserAgent = SupportTicketRules.Limit(request.UserAgent, SupportTicket.UserAgentMaxLength),
                Viewport = SupportTicketRules.Limit(request.Viewport, SupportTicket.ViewportMaxLength),
                ContextJson = SupportTicketRules.SanitizeContext(request.ContextJson),
                Attachments = attachments
            };
            store.Add(ticket, new SupportTicketOutbox { CreatedUtc = now, NextAttemptUtc = now });

            var saved = await uow.SaveChangesAsync(tct);
            if (!saved.Success)
                return saved.Failed<SupportTicketCreatedDto>();

            logger.LogInformation("Support ticket {SupportTicketId} filed by user {UserId}", ticket.Id, userId);
            return Created(ticket.Id, ticket.Kind);
        }, ct);
    }

    private static Result<SupportTicketCreatedDto> Created(long id, SupportTicketKind kind)
        => Result<SupportTicketCreatedDto>.Ok(new SupportTicketCreatedDto(id, SupportTicketRules.Code(id, kind)));
}
