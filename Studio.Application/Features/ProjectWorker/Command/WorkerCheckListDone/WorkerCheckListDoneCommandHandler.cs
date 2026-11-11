using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;

public class WorkerCheckListDoneCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IProjectActivityLogger activityLogger,
    ISender mediator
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

        if (checkList.TrueForAll(x => x.IsDone))
        {
            if (request.Category == CheckListCategories.ProjectDesignerStep)
                project.DesignerStepId = request.TargetStep;
            else if (request.Category == CheckListCategories.ProjectAlbumStep)
                project.AlbumDesignerStepId = request.TargetStep;
            if (request.Category == CheckListCategories.ProjectEditorStep)
                project.EditorStepId = request.TargetStep;
        }

        var stepsRes = await mediator.Send(new GetWorkerStepsQuery { Category = request.Category }, ct);

        if (!stepsRes.Success)
        {
            var msg = $"دریافت مراحل {request.Category.ToString()} ناموفق: {stepsRes.Message}";
            await activityLogger.LogAsync(
                request.ProjectId,
                msg,
                logType,
                false,
                ct);
            return Result<ChangeProjectWorkerStepResult>.Failed(stepsRes.Message);
        }

        var steps = stepsRes.Data;
        var targetStep = steps.Single(x => x.Id == request.TargetStep);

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
            $"چک لیست ها انجام شد و مرحله پروژه تغییر کرد به {targetStep.Title}",
            logType,
            true,
            ct);

        return Result.Ok();
    }
}