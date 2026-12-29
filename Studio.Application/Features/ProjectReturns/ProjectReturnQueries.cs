using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Projects;
using Studio.Application.Features.ProjectWorker;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectReturns;

/// <summary>The corrections still waiting: the office sees all, a designer or editor the ones they are named for.</summary>
public sealed record GetOpenCorrectionsQuery : IRequest<Result<List<ProjectCorrectionDto>>>;

public sealed class GetOpenCorrectionsQueryHandler(IProjectReturnStore store, ICurrentUserService currentUser, IProjectAccessService projectAccess)
    : IRequestHandler<GetOpenCorrectionsQuery, Result<List<ProjectCorrectionDto>>>
{
    public async Task<Result<List<ProjectCorrectionDto>>> Handle(GetOpenCorrectionsQuery request, CancellationToken ct)
    {
        var works = ProjectWorkKinds.For(currentUser.Role);
        if (works.Length == 0)
            return Result<List<ProjectCorrectionDto>>.Ok([]);
        var rows = await store.OpenCorrectionsAsync(currentUser.IsStaffTeam ? null : currentUser.UserId,
            await projectAccess.DeniedProjectTypeIdsAsync(ct), ct);
        return Result<List<ProjectCorrectionDto>>.Ok(rows.Where(x => works.Contains(x.Work)).ToList());
    }
}

/// <summary>Every return of a project. A designer or editor sees those of their own boards.</summary>
public sealed record GetProjectReturnsQuery(long ProjectId) : IRequest<Result<List<ProjectReturnDto>>>;

public sealed class GetProjectReturnsQueryHandler(
    IStudioUnitOfWork uow, IProjectReturnStore store, ICurrentUserService currentUser, IProjectAccessService projectAccess)
    : IRequestHandler<GetProjectReturnsQuery, Result<List<ProjectReturnDto>>>
{
    public async Task<Result<List<ProjectReturnDto>>> Handle(GetProjectReturnsQuery request, CancellationToken ct)
    {
        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        if (!access.Success)
            return access.Failed<List<ProjectReturnDto>>();
        if (currentUser.IsStaffTeam)
            return Result<List<ProjectReturnDto>>.Ok(await store.HistoryAsync(request.ProjectId, null, ct));

        var mine = new List<ProjectWorkKind>();
        foreach (var work in ProjectWorkKinds.For(currentUser.Role))
            if (await ProjectWorks.All(uow, ProjectWorkKinds.Category(work)).VisibleTo(currentUser).AnyAsync(x => x.ProjectId == request.ProjectId, ct))
                mine.Add(work);
        return Result<List<ProjectReturnDto>>.Ok(mine.Count == 0 ? [] : await store.HistoryAsync(request.ProjectId, mine, ct));
    }
}

/// <summary>What can be sent back for correction when the project's status goes back.</summary>
public sealed record GetReturnWorksQuery(long ProjectId) : IRequest<Result<List<ProjectWorkPeopleDto>>>;

public sealed class GetReturnWorksQueryHandler(IProjectReturnStore store, IProjectAccessService projectAccess)
    : IRequestHandler<GetReturnWorksQuery, Result<List<ProjectWorkPeopleDto>>>
{
    public async Task<Result<List<ProjectWorkPeopleDto>>> Handle(GetReturnWorksQuery request, CancellationToken ct)
    {
        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        return access.Success
            ? Result<List<ProjectWorkPeopleDto>>.Ok(await store.WorksAsync(request.ProjectId, ct))
            : access.Failed<List<ProjectWorkPeopleDto>>();
    }
}

/// <summary>«اصلاح انجام شد»: the work is corrected, wherever the card stands. The card and the marks of the times do not move.</summary>
public sealed record MarkCorrectedCommand(long ProjectId, ProjectWorkKind Work) : IRequest<Result>;

public sealed class MarkCorrectedCommandHandler(
    IStudioUnitOfWork uow, ProjectReturnRecorder recorder, ICurrentUserService currentUser, IProjectAccessService projectAccess,
    IProjectActivityLogger activityLogger) : IRequestHandler<MarkCorrectedCommand, Result>
{
    public async Task<Result> Handle(MarkCorrectedCommand request, CancellationToken ct)
    {
        if (!Enum.IsDefined(request.Work))
            return Result.Invalid("نوع کار نامعتبر است");
        var access = await projectAccess.CanAccessProjectAsync(request.ProjectId, ct);
        if (!access.Success)
            return access;
        if (!ProjectWorkKinds.For(currentUser.Role).Contains(request.Work))
            return Result.Forbidden("این کار در بخش شما نیست");
        var assigned = await ProjectStepTransition.AssignedWorkerIdsAsync(uow, request.ProjectId, ProjectWorkKinds.Category(request.Work), ct);
        if (!ProjectStepTransition.MayWorkOn(assigned, currentUser.UserId, currentUser.IsStaffTeam))
            return Result.Forbidden("این کار به شخص دیگری سپرده شده است");

        if (!await recorder.CorrectedAsync(request.ProjectId, request.Work, ct))
            return Result.Ok(); // pressed twice, or a colleague was faster
        var saved = await uow.SaveChangesAsync(ct);
        if (!saved.Success)
            return saved;

        await activityLogger.LogAsync(request.ProjectId, $"اصلاحیه {ProjectWorkKinds.Title(request.Work)} انجام شد", request.Work switch
        {
            ProjectWorkKind.Photo => LogTypes.DesignerStepChange,
            ProjectWorkKind.Album => LogTypes.AlbumStepChange,
            _ => LogTypes.EditorStepChange
        }, true, ct);
        return Result.Ok();
    }
}
