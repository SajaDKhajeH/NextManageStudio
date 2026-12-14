using FluentValidation;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Runtime;

public class SurveyLinkDto
{
    public string Url { get; set; }
}

// ---------------------------------------------------------------- approve

/// <summary>Staff approval of a waiting invitation. Idempotent: approving an approved invitation again changes nothing.</summary>
public class ApproveSurveyInvitationCommand : IRequest<Result>
{
    public long Id { get; set; }
    /// <summary>"mother" | "father"; required when the rule's receiver is manual.</summary>
    public string Recipient { get; set; }
}

public class ApproveSurveyInvitationCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<ApproveSurveyInvitationCommand, Result>
{
    public Task<Result> Handle(ApproveSurveyInvitationCommand request, CancellationToken ct)
        => uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"survey-invitation:{request.Id}", tct);
            var inv = await uow.SurveyInvitations.FirstOrDefaultAsync(i => i.Id == request.Id, tct);
            if (inv is null)
                return Result.NotFound("دعوت‌نامه یافت نشد");

            var wanted = request.Recipient?.Trim().ToLowerInvariant() switch
            {
                "mother" => SurveyReceiver.Mother,
                "father" => SurveyReceiver.Father,
                null or "" => (SurveyReceiver?)null,
                _ => SurveyReceiver.Manual // sentinel: invalid
            };
            if (wanted == SurveyReceiver.Manual)
                return Result.Invalid("گیرندهٔ نامعتبر");

            if (inv.Status is SurveyInvitationStatus.Scheduled or SurveyInvitationStatus.Queued or SurveyInvitationStatus.Sent or SurveyInvitationStatus.Answered)
                return Result.Ok(); // already approved / past approval (idempotent)
            if (inv.Status != SurveyInvitationStatus.Manual)
                return Result.Conflict("این دعوت‌نامه دیگر قابل تأیید نیست");

            if (!await uow.SurveySettings.AnyAsync(s => s.Enabled, tct))
                return Result.Conflict("نظرسنجی غیرفعال است");

            var role = inv.Receiver == SurveyReceiver.Manual ? wanted : inv.Receiver;
            if (role is null)
                return Result.Invalid("گیرندهٔ پیامک را انتخاب کنید");

            var contact = await uow.Projects.AsNoTracking().Where(p => p.Id == inv.ProjectId)
                .Select(p => new
                {
                    p.IsFailed,
                    Mobile = role == SurveyReceiver.Mother ? p.Family.Mother.Mobile : p.Family.Father.Mobile,
                    OptOut = role == SurveyReceiver.Mother ? (bool?)p.Family.Mother.SurveyOptOut : (bool?)p.Family.Father.SurveyOptOut
                }).FirstOrDefaultAsync(tct);
            if (contact is null || contact.IsFailed)
                return Result.Conflict("پروژه دیگر معتبر نیست");
            if (contact.OptOut == true)
                return Result.Invalid("گیرنده دریافت پیامک نظرسنجی را غیرفعال کرده است");
            if (SurveyContacts.NormalizeMobile(contact.Mobile) is null)
                return Result.Invalid("شمارهٔ موبایل گیرندهٔ انتخاب‌شده ثبت نشده یا نامعتبر است");

            inv.ApprovedReceiver = role;
            inv.ApprovedByUserId = currentUser.UserId;
            inv.Status = SurveyInvitationStatus.Scheduled;
            return await uow.SaveChangesAsync(tct);
        }, ct);
}

// ---------------------------------------------------------------- link

public record GetSurveyInvitationLinkQuery(long Id) : IRequest<Result<SurveyLinkDto>>;

public class GetSurveyInvitationLinkQueryHandler(
    IStudioUnitOfWork uow, ICurrentTenantService tenant, ISurveyTokenService tokens, IOptions<SurveyOptions> options)
    : IRequestHandler<GetSurveyInvitationLinkQuery, Result<SurveyLinkDto>>
{
    public async Task<Result<SurveyLinkDto>> Handle(GetSurveyInvitationLinkQuery request, CancellationToken ct)
    {
        var inv = await uow.SurveyInvitations.AsNoTracking()
            .Where(i => i.Id == request.Id).Select(i => new { i.Status, i.TokenProtected, i.ExpiresAtUtc }).FirstOrDefaultAsync(ct);
        if (inv is null)
            return Result<SurveyLinkDto>.NotFound("دعوت‌نامه یافت نشد");
        // Only a sent, unexpired, unanswered invitation has a link worth showing.
        if (inv.Status != SurveyInvitationStatus.Sent || inv.TokenProtected is null || inv.ExpiresAtUtc <= DateTime.UtcNow || !tokens.IsAvailable)
            return Result<SurveyLinkDto>.Conflict("لینکی برای این دعوت‌نامه در دسترس نیست");

        var domain = await uow.Tenants.AsNoTracking().Where(t => t.Id == tenant.CurrentTenant.TenantId).Select(t => t.DomainName).FirstOrDefaultAsync(ct);
        var url = SurveyLinkBuilder.Build(options.Value, domain, tokens.Reveal(inv.TokenProtected));
        return url is null
            ? Result<SurveyLinkDto>.Conflict("آدرس عمومی نظرسنجی تنظیم نشده است")
            : Result<SurveyLinkDto>.Ok(new SurveyLinkDto { Url = url });
    }
}
