using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker;

/// <summary>
/// Worker step-transition rules shared by <c>ChangeProjectWorkerStep</c> and <c>WorkerCheckListDone</c> (SEC-F03), so the
/// checklist path can no longer skip the assignment and permission rules the step board enforces.
/// </summary>
public static class ProjectStepTransition
{
    /// <summary>The designers / album designers / editors assigned to the project's active parts for <paramref name="category"/>.</summary>
    public static async Task<List<long>> AssignedWorkerIdsAsync(
        IStudioUnitOfWork uow, long projectId, CheckListCategories? category, CancellationToken ct)
        => category switch
        {
            CheckListCategories.ProjectDesignerStep => await uow.ProjectPhotos
                .Where(x => x.ProjectTime.ProjectId == projectId)
                .Where(x => x.ProjectTime.PhotosActive)
                .Where(x => x.DesignerId != null)
                .Select(x => x.DesignerId ?? 0)
                .ToListAsync(ct),
            CheckListCategories.ProjectAlbumStep => await uow.ProjectAlbums
                .Where(x => x.ProjectTime.AlbumActive)
                .Where(x => x.ProjectTime.ProjectId == projectId)
                .Where(x => x.DesignerId != null)
                .Select(x => x.DesignerId ?? 0)
                .ToListAsync(ct),
            CheckListCategories.ProjectEditorStep => await uow.ProjectVideos
                .Where(x => x.ProjectTime.VideosActive)
                .Where(x => x.ProjectTime.ProjectId == projectId)
                .Where(x => x.EditorId != null)
                .Select(x => x.EditorId ?? 0)
                .ToListAsync(ct),
            _ => []
        };

    /// <summary>Unassigned projects are open to the team; assigned ones only to their workers and core staff.</summary>
    public static bool MayWorkOn(IReadOnlyCollection<long> assignedWorkerIds, long userId, bool isStaffTeam)
        => assignedWorkerIds.Count == 0 || assignedWorkerIds.Contains(userId) || isStaffTeam;

    /// <summary>
    /// A forward move from <paramref name="currentStepId"/> to <paramref name="targetStepId"/> within the steps the
    /// user may use (<see cref="StepAccess"/>): both must be among them and the target must be later.
    /// </summary>
    public static Result CheckForwardMove(IReadOnlyList<GetWorkerStepsDto> steps, long currentStepId, long targetStepId)
    {
        var target = steps.FirstOrDefault(x => x.Id == targetStepId);
        if (target == null)
            return Result.Invalid("مرحله مقصد نامعتبر است یا به آن دسترسی ندارید");

        var current = steps.FirstOrDefault(x => x.Id == currentStepId);
        if (current == null)
            return Result.Forbidden("شما به مرحله فعلی پروژه دسترسی ندارید");

        if (target.Priority <= current.Priority)
            return Result.Invalid("ثبت چک لیست فقط برای رفتن به مرحله بعد است");

        return Result.Ok();
    }
}
