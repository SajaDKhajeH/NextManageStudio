using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;

/// <summary>
/// Ticks the checklist of the step a project is leaving and, when everything is done, moves it forward. Every rule is
/// checked before anything changes (SEC-D02 / SEC-F03): the project's real current step, the user's step permissions,
/// assignment to the project, and a permitted forward move — the same rules the step board enforces.
/// </summary>
public class WorkerCheckListDoneCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IProjectActivityLogger activityLogger,
    ISender mediator,
    ProjectReturnRecorder returns,
    StepSmsStager stepSms
) : IRequestHandler<WorkerCheckListDoneCommand, Result>
{
    public async Task<Result> Handle(WorkerCheckListDoneCommand request, CancellationToken ct)
    {
        var logType = request.Category == CheckListCategories.ProjectDesignerStep
            ? LogTypes.DesignerStepChange
            : request.Category == CheckListCategories.ProjectAlbumStep
            ? LogTypes.AlbumStepChange : LogTypes.EditorStepChange;

        var project = await uow.Projects
            .Where(x => x.Id == request.ProjectId)
            .SingleOrDefaultAsync(ct);
        if (project == null)
            return Result.NotFound("پروژه ای با این شناسه یافت نشد");

        var category = request.Category ?? CheckListCategories.None;
        if (category is not (CheckListCategories.ProjectDesignerStep or CheckListCategories.ProjectEditorStep
            or CheckListCategories.ProjectAlbumStep))
            return Result.Invalid("نوع مرحله نامعتبر است");

        // A project that has no step yet is treated as being on the first step — the same rule
        // ChangeProjectWorkerStep applies before it shows that step's checklist.
        var projectStep = ProjectStepCheckList.CurrentStepOf(project, category);
        if (projectStep == null)
        {
            var firstStep = await StepHelper.GetFirstStepAsync(
                currentUserService.UserRoleId,
                currentUserService.Role == Domain.Enums.Roles.Admin,
                category,
                uow,
                ct);
            if (!firstStep.Success)
                return Result.Failed(firstStep.ErrorType, firstStep.Message);
            projectStep = firstStep.Data;
        }

        // SEC-D02: the client names the step it is leaving; it must be the project's real current step. This also
        // stops a forged step id (e.g. another tenant's) from reaching any checklist rows.
        if (projectStep != request.CurrentStep)
            return Result.Conflict("مرحله پروژه تغییر کرده است. لطفاً صفحه را دوباره بارگذاری کنید.");

        // SEC-F03: the steps this user may use (permission-filtered), assignment and a permitted forward move.
        var stepsRes = await mediator.Send(new GetWorkerStepsQuery { Category = request.Category }, ct);
        if (!stepsRes.Success)
            return Result.Failed(stepsRes.ErrorType, stepsRes.Message);
        var steps = stepsRes.Data;

        var assigned = await ProjectStepTransition.AssignedWorkerIdsAsync(uow, project.Id, category, ct);
        if (!ProjectStepTransition.MayWorkOn(assigned, currentUserService.UserId, currentUserService.IsStaffTeam))
            return Result.Forbidden("شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");

        var move = ProjectStepTransition.CheckForwardMove(steps, projectStep.Value, request.TargetStep);
        if (!move.Success)
            return move;
        var targetStep = steps.First(x => x.Id == request.TargetStep);

        var (checkList, _) = await ProjectStepCheckList.LoadOrCreateAsync(uow, project, projectStep.Value, category, ct);

        var now = DateTime.Now;
        foreach (var item in checkList)
        {
            var requestItem = request.Items?.FirstOrDefault(x => x.Id == item.ItemId);
            if (requestItem == null)
                return Result.Invalid("وضعیت همه موارد چک لیست باید ارسال شود");

            item.IsDone = requestItem.IsDone;
            item.DoneById = currentUserService.UserId;
            item.DoneTime = now;
        }

        var moved = checkList.TrueForAll(x => x.IsDone);
        if (moved)
        {
            if (category == CheckListCategories.ProjectDesignerStep)
                project.DesignerStepId = targetStep.Id;
            else if (category == CheckListCategories.ProjectAlbumStep)
                project.AlbumDesignerStepId = targetStep.Id;
            else if (category == CheckListCategories.ProjectEditorStep)
                project.EditorStepId = targetStep.Id;

            await returns.MovedForwardAsync(project.Id, ProjectWorkKinds.Board(ProjectWorkKinds.Of(category).Value), targetStep.Priority,
                steps.All(x => x.Priority <= targetStep.Priority), ct);
            await stepSms.MovedAsync(project, category, targetStep.Id, forward: true, ct);
        }

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            await activityLogger.LogAsync(
                request.ProjectId,
                 $"ذخیره تغییر مرحله بعد و انجام چک لیست ها ناموفق: {result.Message}",
                logType,
                false,
                ct);
            return Result.Failed(result.Message);
        }

        await activityLogger.LogAsync(
            request.ProjectId,
            moved
                ? $"چک لیست ها انجام شد و مرحله پروژه تغییر کرد به {targetStep.Title}"
                : "وضعیت چک لیست ذخیره شد (همه موارد انجام نشده‌اند)",
            logType,
            true,
            ct);

        return Result.Ok();
    }
}
