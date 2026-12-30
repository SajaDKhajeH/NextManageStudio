using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.Projects.Dtos;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.ChangeStep;

public class ChangeProjectWorkerStepCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IProjectActivityLogger activityLogger,
    ISender mediator,
    ProjectReturnRecorder returns,
    StepSmsStager stepSms)
    : IRequestHandler<ChangeProjectWorkerStepCommand, Result<ChangeProjectWorkerStepResult>>
{
    private LogTypes _logType;

    public async Task<Result<ChangeProjectWorkerStepResult>> Handle(ChangeProjectWorkerStepCommand request,
        CancellationToken ct)
    {
        _logType = GetLogType(request.Category);
        var project = await uow.Projects
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            await LogAsync(request.Id, "پروژه‌ای با این شناسه یافت نشد", false, ct);
            return Result<ChangeProjectWorkerStepResult>.Failed("پروژه ای با این شناسه یافت نشد");
        }

        if (request.TargetStepId == 0)
        {
            return await RemoveProjectWorkerAsync(project, request, ct);
        }

        var stepsRes = await mediator.Send(new GetWorkerStepsQuery { Category = request.Category }, ct);

        if (!stepsRes.Success)
        {
            string msg = $"دریافت مراحل {request.Category.ToString()} ناموفق: {stepsRes.Message}";
            await LogAsync(project.Id, msg, false, ct);
            return Result<ChangeProjectWorkerStepResult>.Failed(stepsRes.Message);
        }

        var steps = stepsRes.Data;
        var targetStep = steps.Single(x => x.Id == request.TargetStepId);
        GetWorkerStepsDto currentStep = null;

        // SEC-F03: shared with WorkerCheckListDone.
        List<long> workerIds = await ProjectStepTransition.AssignedWorkerIdsAsync(uow, project.Id, request.Category, ct);

        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            currentStep = project.DesignerStepId == null ? null : steps.Single(x => x.Id == project.DesignerStepId);


            if (workerIds.Any() && !workerIds.Contains(currentUserService.UserId) &&
                !currentUserService.IsStaffTeam)
            {
                await LogAsync(project.Id, "تلاش ناموفق: شخص دیگری مسئول پروژه است", false, ct);
                return Result<ChangeProjectWorkerStepResult>.Failed(
                    "شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }
        else if (request.Category == CheckListCategories.ProjectAlbumStep)
        {
            currentStep = project.AlbumDesignerStepId == null ? null : steps.Single(x => x.Id == project.AlbumDesignerStepId);

            if (workerIds.Any() && !workerIds.Contains(currentUserService.UserId) &&
                          !currentUserService.IsStaffTeam)
            {
                await LogAsync(project.Id, "تلاش ناموفق: شخص دیگری مسئول پروژه است", false, ct);
                return Result<ChangeProjectWorkerStepResult>.Failed(
                    "شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            currentStep = project.EditorStepId == null ? null : steps.Single(x => x.Id == project.EditorStepId);

            if (workerIds.Any() && !workerIds.Contains(currentUserService.UserId) &&
                                    !currentUserService.IsStaffTeam)
            {
                await LogAsync(project.Id, "تلاش ناموفق: شخص دیگری مسئول پروژه است", false, ct);
                return Result<ChangeProjectWorkerStepResult>.Failed(
                    "شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }


        // قوانین جلو رفتن یک مرحله
        if (currentStep == null)
        {
            if (steps.Any(x => x.Priority < targetStep.Priority && x.Id != 0))
            {
                bool isAdmin = currentUserService.Role == Domain.Enums.Roles.Admin;
                if (request.Category == CheckListCategories.ProjectDesignerStep)
                {
                    if (workerIds.Contains(currentUserService.UserId) || isAdmin)
                    {
                        var firstStepRes = await StepHelper.GetFirstStepAsync(
                            currentUserService.UserRoleId,
                            isAdmin,
                            request.Category.Value,
                            uow,
                            ct);

                        if (!firstStepRes.Success)
                        {
                            return Result<ChangeProjectWorkerStepResult>.Failed(firstStepRes.Message);
                        }

                        currentStep = steps.Single(x => x.Id == firstStepRes.Data);
                    }
                }
                else if (request.Category == CheckListCategories.ProjectAlbumStep)
                {
                    if (workerIds.Contains(currentUserService.UserId) || isAdmin)
                    {
                        var firstStepRes = await StepHelper.GetFirstStepAsync(
                            currentUserService.UserRoleId,
                            isAdmin,
                            request.Category.Value,
                            uow,
                            ct);

                        if (!firstStepRes.Success)
                        {
                            return Result<ChangeProjectWorkerStepResult>.Failed(firstStepRes.Message);
                        }

                        currentStep = steps.Single(x => x.Id == firstStepRes.Data);
                    }
                }
                else if (request.Category == CheckListCategories.ProjectEditorStep)
                {
                    if (workerIds.Contains(currentUserService.UserId) || isAdmin)
                    {
                        var firstStepRes = await StepHelper.GetFirstStepAsync(
                            currentUserService.UserRoleId,
                            isAdmin,
                            request.Category.Value,
                            uow,
                            ct);

                        if (!firstStepRes.Success)
                        {
                            return Result<ChangeProjectWorkerStepResult>.Failed(firstStepRes.Message);
                        }

                        currentStep = steps.Single(x => x.Id == firstStepRes.Data);
                    }
                }

                if (currentStep == null)
                {
                    await LogAsync(project.Id, "تلاش ناموفق: پرش بیش از یک مرحله", false, ct);
                    return Result<ChangeProjectWorkerStepResult>.Failed("لطفا مراحل را یکی یکی پیش ببرید!");
                }

                if (steps.Any(x => x.Priority < targetStep.Priority && x.Priority > currentStep.Priority))
                {
                    await LogAsync(project.Id, "تلاش ناموفق: پرش بیش از یک مرحله", false, ct);
                    return Result<ChangeProjectWorkerStepResult>.Failed("لطفا مراحل را یکی یکی پیش ببرید!");
                }
            }
        }
        else
        {
            if (targetStep.Id == currentStep.Id)
            {
                await LogAsync(project.Id, "تلاش ناموفق: مرحله فعلی همان مرحله مقصد است", false, ct);
                return Result<ChangeProjectWorkerStepResult>.Failed("شما الان در همین وضعیت قرار دارید");
            }


            var isGoingNext = targetStep.Priority > currentStep.Priority;
            var isGoingPre = !isGoingNext;


            if (isGoingNext)
            {
                var jumpingSteps = steps
                        .Where(x => x.Priority > currentStep.Priority)
                        .Where(x => x.Priority < targetStep.Priority)
                        .ToList();

                if (!currentStep.CanGoNext)
                {
                    return Result<ChangeProjectWorkerStepResult>.Failed("شما مجوز رفتن به مرحله بعد را ندارید");
                }
                var canNotGoNextStep = jumpingSteps.FirstOrDefault(x => !x.CanGoNext);
                if (canNotGoNextStep != null)
                {
                    return Result<ChangeProjectWorkerStepResult>.Failed($"شما مجوز رفتن به مرحله بعد از {canNotGoNextStep.Title} را ندارید");
                }
            }

            if (isGoingPre)
            {
                var jumpingSteps = steps
                        .Where(x => x.Priority < currentStep.Priority)
                        .Where(x => x.Priority > targetStep.Priority)
                        .ToList();
                if (!currentStep.CanGoPre)
                {
                    return Result<ChangeProjectWorkerStepResult>.Failed("شما مجوز رفتن به مرحله قبل را ندارید");
                }

                var canNotGoPreStep = jumpingSteps.FirstOrDefault(x => !x.CanGoPre);
                if (canNotGoPreStep != null)
                {
                    return Result<ChangeProjectWorkerStepResult>.Failed($"شما مجوز رفتن به مرحله قبل از {canNotGoPreStep.Title} را ندارید");
                }
            }

            if (isGoingNext)
            {
                // SEC-D02: the checklist of THIS project for the step it is leaving (its own copy, created on first use).
                var (projectWorkerCheckList, created) = await ProjectStepCheckList.LoadOrCreateAsync(
                    uow, project, currentStep.Id, request.Category ?? CheckListCategories.None, ct);
                if (created)
                {
                    var res = await uow.SaveChangesAsync(ct);
                    if (!res.Success)
                    {
                        return Result<ChangeProjectWorkerStepResult>.Failed(res.Message);
                    }
                }

                if (projectWorkerCheckList.Any())
                {
                    await LogAsync(project.Id, $"نمایش چک لیست هنگام تغییر مرحله به {targetStep.Title}", false, ct);
                    return Result<ChangeProjectWorkerStepResult>.Ok(new ChangeProjectWorkerStepResult
                    {
                        HasUnDoneCheckList = true,
                        CheckList = projectWorkerCheckList.Select(x => new ProjectCheckListDto
                        {
                            Title = x.Title,
                            ItemId = x.ItemId,
                            IsDone = false,
                            Priority = x.Priority
                        }).OrderBy(x => x.Priority).ToList()
                    });
                }
            }
        }

        string returnText = null;
        var board = ProjectWorkKinds.Board(ProjectWorkKinds.Of(request.Category) ?? ProjectWorkKind.Photo);
        if (currentStep != null && targetStep.Priority < currentStep.Priority)
        {
            if (request.Return != null)
            {
                var added = await returns.AddAsync(project.Id, board, Stage(currentStep), Stage(targetStep), request.Return, ct);
                if (!added.Success)
                    return Result<ChangeProjectWorkerStepResult>.Failed(added.ErrorType, added.Message);
                returnText = added.Data;
            }
        }
        else
            await returns.MovedForwardAsync(project.Id, board, targetStep.Priority, steps.All(x => x.Priority <= targetStep.Priority), ct);

        // تغییر مرحله موفق
        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            project.DesignerStepId = request.TargetStepId;
            //if (project.DesignerId == null)
            //    project.DesignerId = currentUserService.UserId;
        }
        if (request.Category == CheckListCategories.ProjectAlbumStep)
        {
            project.AlbumDesignerStepId = request.TargetStepId;
            //if (project.AlbumDesignerId == null)
            //    project.AlbumDesignerId = currentUserService.UserId;
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            project.EditorStepId = request.TargetStepId;
            //if (project.EditorId == null)
            //    project.EditorId = currentUserService.UserId;
        }

        // The customer's SMS of the step is queued (or cancelled) in the save of the move.
        await stepSms.MovedAsync(project, request.Category, request.TargetStepId,
            forward: currentStep == null || targetStep.Priority > currentStep.Priority, ct);

        project.LastStepChangeTime = DateTime.Now;
        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
        {
            await LogAsync(project.Id, $"ذخیره تغییر مرحله ناموفق: {result.Message}", false, ct);
            return Result<ChangeProjectWorkerStepResult>.Failed(result.Message);
        }

        if (returnText != null)
            await activityLogger.LogAsync(project.Id, returnText, LogTypes.StageReturn, true, ct);
        else
            await LogAsync(project.Id, $"مرحله پروژه تغییر کرد به {targetStep.Title}", true, ct);
        return Result<ChangeProjectWorkerStepResult>.Ok(
            new ChangeProjectWorkerStepResult { HasUnDoneCheckList = false });
    }

    private static ReturnStage Stage(GetWorkerStepsDto step) => new(step.Id, step.Title, step.Priority);

    private LogTypes GetLogType(CheckListCategories? category)
    {
        return category switch
        {
            CheckListCategories.ProjectDesignerStep => LogTypes.DesignerStepChange,
            CheckListCategories.ProjectAlbumStep => LogTypes.AlbumStepChange,
            _ => LogTypes.EditorStepChange
        };
    }

    private async Task LogAsync(long projectId, string msg, bool isSuccess, CancellationToken ct)
    {
        await activityLogger.LogAsync(
            projectId,
            msg,
            _logType,
            isSuccess,
            ct);
    }

    private async Task<Result<ChangeProjectWorkerStepResult>> RemoveProjectWorkerAsync(
        Project project,
        ChangeProjectWorkerStepCommand request,
        CancellationToken ct)
    {
        string returnText = null;
        if (ProjectWorkKinds.Of(request.Category) is { } work)
        {
            var assigned = await ProjectStepTransition.AssignedWorkerIdsAsync(uow, project.Id, request.Category, ct);
            if (!ProjectStepTransition.MayWorkOn(assigned, currentUserService.UserId, currentUserService.IsStaffTeam))
                return Result<ChangeProjectWorkerStepResult>.Forbidden("شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");

            if (request.Return != null)
            {
                // A card without a step stands in the first step the user may see.
                var currentId = ProjectStepCheckList.CurrentStepOf(project, request.Category);
                if (currentId == null)
                {
                    var first = await StepHelper.GetFirstStepAsync(currentUserService.UserRoleId, currentUserService.Role == Domain.Enums.Roles.Admin,
                        request.Category.Value, uow, ct);
                    if (!first.Success)
                        return Result<ChangeProjectWorkerStepResult>.Failed(first.Message);
                    currentId = first.Data;
                }
                var current = await uow.Items.AsNoTracking().Where(x => x.Id == currentId).Select(x => new { x.Title, x.Priority }).SingleOrDefaultAsync(ct);
                var added = await returns.AddAsync(project.Id, ProjectWorkKinds.Board(work), new(currentId, current?.Title, current?.Priority ?? 0),
                    new(null, "پروژه‌های آزاد", 0), request.Return, ct);
                if (!added.Success)
                    return Result<ChangeProjectWorkerStepResult>.Failed(added.ErrorType, added.Message);
                returnText = added.Data;
            }
        }

        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            project.DesignerStepId = null;
            //project.DesignerId = null;
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            project.EditorStepId = null;
            //project.EditorId = null;
        }
        else if (request.Category == CheckListCategories.ProjectAlbumStep)
        {
            project.AlbumDesignerStepId = null;
            //project.AlbumDesignerId = null;
        }
        await stepSms.MovedAsync(project, request.Category, null, forward: false, ct);

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            await LogAsync(project.Id, $"حذف مسئول از پروژه ناموفق: {result.Message}", false, ct);
            return Result<ChangeProjectWorkerStepResult>.Failed(result.Message);
        }

        // APP-001: logged only after the removal was saved (was logged before it ran).
        if (returnText != null)
            await activityLogger.LogAsync(project.Id, returnText, LogTypes.StageReturn, true, ct);
        else
            await LogAsync(project.Id, "حذف مسئول از پروژه", true, ct);

        return Result<ChangeProjectWorkerStepResult>.Ok(
            new ChangeProjectWorkerStepResult { HasUnDoneCheckList = false });
    }
}