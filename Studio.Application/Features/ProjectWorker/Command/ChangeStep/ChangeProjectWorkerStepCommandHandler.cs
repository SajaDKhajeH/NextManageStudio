using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.ChangeStep;

public class ChangeProjectWorkerStepCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService,
    IProjectActivityLogger activityLogger)
    : IRequestHandler<ChangeProjectWorkerStepCommand, Result<ChangeProjectWorkerStepResult>>
{
    public async Task<Result<ChangeProjectWorkerStepResult>> Handle(ChangeProjectWorkerStepCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
            .Where(x => x.Id == request.Id)
            .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            await activityLogger.LogAsync(request.Id, "ChangeStep", "پروژه‌ای با این شناسه یافت نشد", false, cancellationToken);
            return Result<ChangeProjectWorkerStepResult>.Failed("پروژه ای با این شناسه یافت نشد");
        }

        if (request.TargetStepId == Guid.Empty)
        {
            await activityLogger.LogAsync(project.Id, "ChangeStep", "حذف مسئول از پروژه", true, cancellationToken);
            return await RemoveProjectWorkerAsync(project, request, cancellationToken);
        }

        var stepsQuery = new GetWorkerStepsQueryHandler(uow, currentUserService);
        var stepsRes = await stepsQuery.Handle(new GetWorkerStepsQuery { Category = request.Category }, cancellationToken);

        if (!stepsRes.Success)
        {
            await activityLogger.LogAsync(project.Id, "ChangeStep", $"دریافت مراحل {request.Category.ToString()} ناموفق: {stepsRes.Message}", false, cancellationToken);
            return Result<ChangeProjectWorkerStepResult>.Failed(stepsRes.Message);
        }

        var steps = stepsRes.Data;
        var targetStep = steps.Single(x => x.Id == request.TargetStepId);
        GetWorkerStepsDto currentStep = null;

        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            currentStep = project.DesignerStepId == null ? null : steps.Single(x => x.Id == project.DesignerStepId);
            if (project.DesginerId != null && project.DesginerId != currentUserService.UserId)
            {
                await activityLogger.LogAsync(project.Id, "ChangeStep", "تلاش ناموفق: شخص دیگری مسئول پروژه است", false, cancellationToken);
                return Result<ChangeProjectWorkerStepResult>.Failed("شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            currentStep = project.EditorStepId == null ? null : steps.Single(x => x.Id == project.EditorStepId);
            if (project.EditorId != null && project.EditorId != currentUserService.UserId)
            {
                await activityLogger.LogAsync(project.Id, "ChangeStep", "تلاش ناموفق: شخص دیگری مسئول پروژه است", false, cancellationToken);
                return Result<ChangeProjectWorkerStepResult>.Failed("شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }

        // قوانین جلو رفتن یک مرحله
        if (currentStep == null)
        {
            if (steps.Any(x => x.Priority < targetStep.Priority && x.Id != Guid.Empty))
            {
                await activityLogger.LogAsync(project.Id, "ChangeStep", "تلاش ناموفق: پرش بیش از یک مرحله", false, cancellationToken);
                return Result<ChangeProjectWorkerStepResult>.Failed("لطفا مراحل را یکی یکی پیش ببرید!");
            }
        }
        else
        {
            if (steps.Any(x => x.Priority > currentStep.Priority && x.Priority < targetStep.Priority))
            {
                await activityLogger.LogAsync(project.Id, "ChangeStep", "تلاش ناموفق: پرش بیش از یک مرحله", false, cancellationToken);
                return Result<ChangeProjectWorkerStepResult>.Failed("لطفا مراحل را یکی یکی پیش ببرید!");
            }

            if (targetStep.Id == currentStep.Id)
            {
                await activityLogger.LogAsync(project.Id, "ChangeStep", "تلاش ناموفق: مرحله فعلی همان مرحله مقصد است", false, cancellationToken);
                return Result<ChangeProjectWorkerStepResult>.Failed("شما الان در همین وضعیت قرار دارید");
            }
        }

        // تغییر مرحله موفق
        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            project.DesignerStepId = request.TargetStepId;
            if (project.DesginerId == null)
                project.DesginerId = currentUserService.UserId;
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            project.EditorStepId = request.TargetStepId;
            if (project.EditorId == null)
                project.EditorId = currentUserService.UserId;
        }

        uow.Projects.Update(project);
        var result = await uow.SaveChangesAsync(cancellationToken);

        if (!result.Success)
        {
            await activityLogger.LogAsync(project.Id, "ChangeStep", $"ذخیره تغییر مرحله ناموفق: {result.Message}", false, cancellationToken);
            return Result<ChangeProjectWorkerStepResult>.Failed(result.Message);
        }

        await activityLogger.LogAsync(project.Id, "ChangeStep", $"مرحله پروژه تغییر کرد به {targetStep.Title}", true, cancellationToken);
        return Result<ChangeProjectWorkerStepResult>.Ok(new ChangeProjectWorkerStepResult { HasUnDoneCheckList = false });
    }

    private async Task<Result<ChangeProjectWorkerStepResult>> RemoveProjectWorkerAsync(Project project, ChangeProjectWorkerStepCommand request, CancellationToken cancellationToken)
    {
        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            project.DesignerStepId = null;
            project.DesginerId = null;
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            project.EditorStepId = null;
            project.EditorId = null;
        }

        uow.Projects.Update(project);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<ChangeProjectWorkerStepResult>.Failed(result.Message);
        }
        return Result<ChangeProjectWorkerStepResult>.Ok(new ChangeProjectWorkerStepResult { HasUnDoneCheckList = false });
    }
}