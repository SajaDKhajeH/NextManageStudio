using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectReturns;

/// <summary>What the person who sends a project back says about it.</summary>
public sealed class ProjectReturnInput
{
    public string Reason { get; set; }
    /// <summary>Has to be answered, yes or no.</summary>
    public bool? IsCorrection { get; set; }
    /// <summary>Only for a change of the project's status: whose work has to be corrected. On a board it is the board's own.</summary>
    public List<ProjectWorkKind> Works { get; set; }
}

/// <summary>A stage of the project's status or of a board. <paramref name="Id"/> null = the free projects of a board.</summary>
public sealed record ReturnStage(long? Id, string Title, int Priority);

public static class ProjectWorkKinds
{
    public static readonly ProjectWorkKind[] All = [ProjectWorkKind.Photo, ProjectWorkKind.Video, ProjectWorkKind.Album];

    public static ProjectWorkKind? Of(CheckListCategories? category) => category switch
    {
        CheckListCategories.ProjectDesignerStep => ProjectWorkKind.Photo,
        CheckListCategories.ProjectEditorStep => ProjectWorkKind.Video,
        CheckListCategories.ProjectAlbumStep => ProjectWorkKind.Album,
        _ => null
    };

    public static CheckListCategories Category(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => CheckListCategories.ProjectDesignerStep,
        ProjectWorkKind.Video => CheckListCategories.ProjectEditorStep,
        _ => CheckListCategories.ProjectAlbumStep
    };

    public static ProductionTransitionKind Board(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => ProductionTransitionKind.PhotoStage,
        ProjectWorkKind.Video => ProductionTransitionKind.VideoStage,
        _ => ProductionTransitionKind.AlbumStage
    };

    public static ProjectWorkKind? OfBoard(ProductionTransitionKind kind) => kind switch
    {
        ProductionTransitionKind.PhotoStage => ProjectWorkKind.Photo,
        ProductionTransitionKind.VideoStage => ProjectWorkKind.Video,
        ProductionTransitionKind.AlbumStage => ProjectWorkKind.Album,
        _ => null
    };

    public static string Title(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => "عکس",
        ProjectWorkKind.Video => "فیلم",
        _ => "آلبوم"
    };

    /// <summary>The boards a role works on: the same split as the endpoints of the boards.</summary>
    public static ProjectWorkKind[] For(Domain.Enums.Roles role) => role switch
    {
        Domain.Enums.Roles.Admin or Domain.Enums.Roles.Secretary => All,
        Domain.Enums.Roles.Designer => [ProjectWorkKind.Photo, ProjectWorkKind.Album],
        Domain.Enums.Roles.Editor => [ProjectWorkKind.Video],
        _ => []
    };
}

/// <summary>
/// Records that a project went back, in the same save as the move itself, and closes what a move forward has settled.
/// A return ends when the project is again at the stage it left, or further. A correction ends with it (after a return of
/// the project's status only once the status is past the one in which that work is done: until then nobody has corrected
/// anything), when its board reaches the last step, when the project is finished, or when somebody marks it as corrected.
/// </summary>
public sealed class ProjectReturnRecorder(IProjectReturnStore store, ICurrentUserService currentUser)
{
    public const string ReasonMissing = "برای برگرداندن پروژه به مرحله قبل، علت برگشت را بنویسید. اگر کادر توضیح را نمی‌بینید، صفحه را یک بار تازه کنید.";

    /// <summary>Adds the return to the unit of work (not saved) and gives the text of the activity log.</summary>
    public async Task<Result<string>> AddAsync(
        long projectId, ProductionTransitionKind kind, ReturnStage from, ReturnStage to, ProjectReturnInput input, CancellationToken ct)
    {
        var reason = input?.Reason?.Trim();
        if (string.IsNullOrEmpty(reason))
            return Result<string>.Invalid(ReasonMissing);
        if (reason.Length > ProjectReturn.ReasonMaxLength)
            return Result<string>.Invalid($"علت برگشت نباید بیشتر از {ProjectReturn.ReasonMaxLength} نویسه باشد");
        if (input.IsCorrection is not { } isCorrection)
            return Result<string>.Invalid("مشخص کنید این برگشت اصلاحیه است یا نه");

        List<ProjectWorkKind> works = [];
        if (isCorrection && ProjectWorkKinds.OfBoard(kind) is { } own)
            works = [own];
        else if (isCorrection)
        {
            var active = (await store.WorksAsync(projectId, ct)).Select(x => x.Work).ToList();
            works = (input.Works ?? []).Distinct().ToList();
            if (works.Except(active).Any())
                return Result<string>.Invalid("کار انتخاب‌شده در این پروژه وجود ندارد");
            if (works.Count == 0 && active.Count > 0)
                return Result<string>.Invalid("مشخص کنید کدام کار باید اصلاح شود: عکس، فیلم یا آلبوم");
        }

        store.Add(new ProjectReturn
        {
            ProjectId = projectId,
            Kind = kind,
            FromId = from.Id.Value,
            ToId = to.Id,
            FromTitle = from.Title ?? "",
            ToTitle = to.Title ?? "",
            Reason = reason,
            IsCorrection = isCorrection,
            AtUtc = DateTime.UtcNow,
            Corrections = works.Select(x => new ProjectCorrection { Work = x }).ToList()
        });

        var board = ProjectWorkKinds.OfBoard(kind) is { } work ? $"مرحله آماده‌سازی {ProjectWorkKinds.Title(work)}" : "وضعیت پروژه";
        var mark = !isCorrection ? "اصلاحیه نیست"
            : works.Count == 0 ? "اصلاحیه" : $"اصلاحیه {string.Join("، ", works.Select(ProjectWorkKinds.Title))}";
        return Result<string>.Ok($"{board} از «{from.Title}» به «{to.Title}» برگشت ({mark}). علت: {reason}");
    }

    /// <summary>Closes (not saved) what is settled now that the project moved forward to a stage of <paramref name="kind"/>.</summary>
    /// <param name="atEnd">The stage is the last one of its board, or the status that finishes the project.</param>
    public async Task MovedForwardAsync(long projectId, ProductionTransitionKind kind, int priority, bool atEnd, CancellationToken ct)
    {
        var open = await store.GetOpenAsync(projectId, ct);
        if (open.Count == 0)
            return;

        var own = open.Where(x => x.Kind == kind).ToList();
        var priorities = await store.PrioritiesAsync(kind, own.Select(x => x.FromId).Distinct().ToList(), ct);
        var workStatuses = kind == ProductionTransitionKind.ProjectStatus ? await store.WorkStatusPrioritiesAsync(ct) : [];
        var now = DateTime.UtcNow;
        var projectFinished = atEnd && kind == ProductionTransitionKind.ProjectStatus;
        foreach (var row in open)
        {
            // A stage that was deleted meanwhile can no longer be reached: the next step forward settles it.
            var reached = projectFinished || (row.Kind == kind && (atEnd || !priorities.TryGetValue(row.FromId, out var left) || left <= priority));
            if (reached)
                row.EndedAtUtc ??= now;
            foreach (var correction in row.Corrections.Where(x => x.DoneAtUtc == null))
                if ((reached && (projectFinished || !workStatuses.TryGetValue(correction.Work, out var done) || done < priority)) || (atEnd && ProjectWorkKinds.OfBoard(kind) == correction.Work))
                    (correction.DoneAtUtc, correction.DoneById) = (now, currentUser.UserId);
        }
    }

    /// <summary>Closes (not saved) the open corrections of one work. False when there was none.</summary>
    public async Task<bool> CorrectedAsync(long projectId, ProjectWorkKind work, CancellationToken ct)
    {
        var open = (await store.GetOpenAsync(projectId, ct)).SelectMany(x => x.Corrections)
            .Where(x => x.Work == work && x.DoneAtUtc == null).ToList();
        foreach (var correction in open)
            (correction.DoneAtUtc, correction.DoneById) = (DateTime.UtcNow, currentUser.UserId);
        return open.Count > 0;
    }
}
