using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Projects.Dtos;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using System.Threading;

namespace Studio.Application.Features.ProjectWorker.Command.ChangeStep;

public class ChangeProjectWorkerStepCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) : IRequestHandler<ChangeProjectWorkerStepCommand, Result<ChangeProjectWorkerStepResult>>
{
    public async Task<Result<ChangeProjectWorkerStepResult>> Handle(ChangeProjectWorkerStepCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            return Result<ChangeProjectWorkerStepResult>.Failed("پروژه ای با این شناسه یافت نشد");
        }
        if (request.TargetStepId == Guid.Empty)
        {
            return await RemoveProjectWorkerAsync(project, request, cancellationToken);
        }

        var stepsQuery = new GetWorkerStepsQueryHandler(uow, currentUserService);
        var stepsRes = await stepsQuery.Handle(new GetWorkerStepsQuery
        {
            Category = request.Category
        }, cancellationToken);
        if (!stepsRes.Success)
        {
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
                return Result<ChangeProjectWorkerStepResult>.Failed("شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            currentStep = project.EditorStepId == null ? null : steps.Single(x => x.Id == project.EditorStepId);
            if (project.EditorId != null && project.EditorId != currentUserService.UserId)
            {
                return Result<ChangeProjectWorkerStepResult>.Failed("شخص دیگری به عنوان مسئول کار بر روی این پروژه انتخاب شده");
            }
        }
        if (currentStep == null)
        {
            #region نتواند بیش از یک مرحله جلو برود
            if (steps.Any(x => x.Priority < targetStep.Priority && x.Id != Guid.Empty))
            {
                return Result<ChangeProjectWorkerStepResult>.Failed("لطفا مراحل را یکی یکی پیش ببرید!");
            }
            #endregion
        }
        else
        {
            #region نتواند بیش از یک مرحله جلو برود
            if (steps.Any(x => x.Priority > currentStep.Priority && x.Priority < targetStep.Priority))
            {
                return Result<ChangeProjectWorkerStepResult>.Failed("لطفا مراحل را یکی یکی پیش ببرید!");
            }
            #endregion
            if (targetStep.Id == currentStep.Id)
            {
                return Result<ChangeProjectWorkerStepResult>.Failed("شما الان در همین وضعیت قرار دارید");
            }

            var isGoingNext = targetStep.Priority > currentStep.Priority;
            var isGoingPre = !isGoingNext;

            if (isGoingNext && !currentStep.CanGoNext)
            {
                return Result<ChangeProjectWorkerStepResult>.Failed("شما مجوز رفتن به مرحله بعد را ندارید");
            }

            if (isGoingPre && !currentStep.CanGoPre)
            {
                return Result<ChangeProjectWorkerStepResult>.Failed("شما مجوز رفتن به مرحله قبل را ندارید");
            }

            if (isGoingNext)
            {
                var projectWorkerCheckList = await uow.ProjectCheckListItems
                    .Where(x => x.ParentId == currentStep.Id)
                    .ToListAsync(cancellationToken);

                if (!projectWorkerCheckList.Any())
                {
                    var checkList = await uow.Items
                        .Include(x => x.SubItems)
                        .Where(x => x.Id == currentStep.Id)
                        .SingleAsync(cancellationToken);
                    projectWorkerCheckList = checkList.SubItems.Select(x => new Domain.Entities.Projects.ProjectCheckListItem
                    {
                        ParentId = currentStep.Id,
                        CheckListCategory = request.Category ?? CheckListCategories.None,
                        ItemId = x.Id,
                        Priority = x.Priority,
                        Title = x.Title,
                    }).ToList();
                    if (projectWorkerCheckList.Any())
                    {
                        uow.ProjectCheckListItems.AddRange(projectWorkerCheckList);
                        var res = await uow.SaveChangesAsync(cancellationToken);
                        if (!res.Success)
                        {
                            return Result<ChangeProjectWorkerStepResult>.Failed(res.Message);
                        }
                    }
                }
                //var hasUnDoneCheckList = projectWorkerCheckList.Any(x => !x.IsDone);
                //if (hasUnDoneCheckList)
                //{
                //    return Result<ChangeProjectWorkerStepResult>.Ok(new ChangeProjectWorkerStepResult
                //    {
                //        HasUnDoneCheckList = true,
                //        CheckList = projectWorkerCheckList.Select(x => new ProjectCheckListDto
                //        {
                //            Title = x.Title,
                //            ItemId = x.ItemId,
                //            IsDone = x.IsDone,
                //            Priority = x.Priority
                //        }).OrderBy(x => x.Priority).ToList()
                //    });
                //}
                if (projectWorkerCheckList.Any())
                {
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

        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            project.DesignerStepId = request.TargetStepId;
            if (project.DesginerId == null)
            {
                project.DesginerId = currentUserService.UserId;
            }
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            project.EditorStepId = request.TargetStepId;
            if (project.EditorId == null)
            {
                project.EditorId = currentUserService.UserId;
            }
        }

        uow.Projects.Update(project);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<ChangeProjectWorkerStepResult>.Failed(result.Message);
        }
        return Result<ChangeProjectWorkerStepResult>.Ok(new ChangeProjectWorkerStepResult
        {
            HasUnDoneCheckList = false
        });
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
        return Result<ChangeProjectWorkerStepResult>.Ok(new ChangeProjectWorkerStepResult
        {
            HasUnDoneCheckList = false
        });
    }
}
