using FluentValidation;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.ReleaseNotes.Sync;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ReleaseNotes.Commands.SetReleaseNoteStatus;

/// <summary>Publish, hide (also the rollback of a published item) or return items to draft.</summary>
public record SetReleaseNoteStatusCommand(List<int> Ids, ReleaseNoteStatus Status) : IRequest<Result>;

public class SetReleaseNoteStatusCommandValidator : AbstractValidator<SetReleaseNoteStatusCommand>
{
    public SetReleaseNoteStatusCommandValidator()
    {
        RuleFor(x => x.Ids).NotEmpty().WithMessage("موردی انتخاب نشده است").Must(x => x == null || x.Count <= 500);
        RuleFor(x => x.Status).IsInEnum().WithMessage("وضعیت معتبر نیست");
    }
}

public class SetReleaseNoteStatusCommandHandler(IStudioUnitOfWork uow, TimeProvider clock,
    ICurrentUserService currentUser, ICurrentTenantService tenantService, IOptions<ReleaseNoteSyncOptions> sync)
    : IRequestHandler<SetReleaseNoteStatusCommand, Result>
{
    public async Task<Result> Handle(SetReleaseNoteStatusCommand request, CancellationToken ct)
    {
        if (sync.Value.IsReplica)
            return Result.Forbidden(ReleaseNoteRules.ReplicaMessage);

        var ids = request.Ids.Distinct().ToList();
        var items = await uow.ReleaseNoteItems.Where(x => ids.Contains(x.Id)).ToListAsync(ct);
        if (items.Count != ids.Count)
            return Result.NotFound("برخی موارد پیدا نشدند؛ صفحه را مجدداً بارگذاری کنید");

        var now = clock.GetUtcNow().UtcDateTime;
        foreach (var item in items)
        {
            item.SetStatus(request.Status, now);
            item.ModifiedAtUtc = now;
            item.ModifiedByTenantId = tenantService.CurrentTenant?.TenantId;
            item.ModifiedByUserId = currentUser.UserId;
        }

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok("وضعیت به‌روزرسانی شد") : saved;
    }
}
