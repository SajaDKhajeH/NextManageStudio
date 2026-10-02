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
            .SingleAsync(ct);

        var checkList = await uow.ProjectCheckListItems
            .Where(x => x.CheckListCategory == request.Category && x.ParentId == request.CurrentStep)
            .ToListAsync(ct);

        var now = DateTime.Now;
        foreach (var item in checkList)
        {
            var requestItem = request.Items.Single(x => x.Id == item.ItemId);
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