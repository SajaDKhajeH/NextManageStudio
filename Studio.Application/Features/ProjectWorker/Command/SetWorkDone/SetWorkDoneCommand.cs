using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.SetWorkDone;

/// <summary>
/// Marks the work of one time of a project as done, or takes the mark back, without moving the project's card: the other
/// times go on as they were. Staff pay counts each person's work from its own mark.
/// </summary>
public class SetWorkDoneCommand : IRequest<Result>
{
    public long ProjectId { get; set; }
    /// <summary>The photo, album or film rows, as <c>GetWorkerProjectTimes</c> returns them.</summary>
    public List<long> WorkIds { get; set; }
    public bool Done { get; set; }
    /// <summary>Set by the endpoint.</summary>
    public CheckListCategories? Category { get; set; }
}

public class SetWorkDoneCommandValidator : AbstractValidator<SetWorkDoneCommand>
{
    public SetWorkDoneCommandValidator()
    {
        RuleFor(x => x.ProjectId).GreaterThan(0).WithMessage("پروژه مشخص نیست");
        RuleFor(x => x.WorkIds).Must(x => x is { Count: > 0 and <= 200 }).WithMessage("کاری انتخاب نشده است");
    }
}

public class SetWorkDoneCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUser,
    IProjectAccessService projectAccess,
    IProjectActivityLogger activityLogger) : IRequestHandler<SetWorkDoneCommand, Result>
{
    public async Task<Result> Handle(SetWorkDoneCommand request, CancellationToken ct)
    {
        if (request.Category is not (CheckListCategories.ProjectDesignerStep or CheckListCategories.ProjectEditorStep or CheckListCategories.ProjectAlbumStep))
            return Result.Invalid("نوع کار نامعتبر است");
        var category = request.Category.Value;

        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        if (!access.Success)
            return access;
        if (await uow.Projects.AnyAsync(x => x.Id == request.ProjectId && x.IsFailed, ct))
            return Result.Invalid("این پروژه ناموفق ثبت شده است");

        var ids = request.WorkIds.Distinct().ToList();
        var works = await ProjectWorks.All(uow, category).Where(x => x.ProjectId == request.ProjectId && ids.Contains(x.Id)).ToListAsync(ct);
        if (works.Count != ids.Count)
            return Result.Conflict("اطلاعات این تایم تغییر کرده است. لطفاً صفحه را دوباره بارگذاری کنید.");
        if (!currentUser.IsStaffTeam && works.Any(x => x.WorkerId != null && x.WorkerId != currentUser.UserId))
            return Result.Forbidden("این کار به شخص دیگری سپرده شده است");

        // A second press changes nothing: the first day stays, because pay is counted from it.
        var changing = works.Where(x => x.DoneAtUtc != null != request.Done).ToList();
        if (changing.Count == 0)
            return Result.Ok();

        var now = DateTime.UtcNow;
        foreach (var row in await ProjectWorks.LoadAsync(uow, category, changing.Select(x => x.Id).ToList(), ct))
        {
            row.DoneAtUtc = request.Done ? now : null;
            row.DoneById = request.Done ? currentUser.UserId : null;
        }
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved;

        await LogAsync(request, category, changing, ct);
        return Result.Ok();
    }

    private async Task LogAsync(SetWorkDoneCommand request, CheckListCategories category, List<ProjectWorkRow> works, CancellationToken ct)
    {
        var timeIds = works.Select(x => x.TimeId).Distinct().ToList();
        var days = await uow.ProjectTimes.AsNoTracking().Where(x => timeIds.Contains(x.Id)).OrderBy(x => x.Date).Select(x => x.Date).ToListAsync(ct);
        var (kind, type) = category switch
        {
            CheckListCategories.ProjectDesignerStep => ("عکس", LogTypes.DesignerStepChange),
            CheckListCategories.ProjectAlbumStep => ("آلبوم", LogTypes.AlbumStepChange),
            _ => ("فیلم", LogTypes.EditorStepChange)
        };
        await activityLogger.LogAsync(request.ProjectId,
            $"کار {kind} تایم {string.Join("، ", days)} {(request.Done ? "انجام شد" : "دوباره باز شد")}", type, true, ct);
    }
}
