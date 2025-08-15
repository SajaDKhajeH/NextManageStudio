using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Command.WorkerCheckListDone;

public class WorkerCheckListDoneCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) : IRequestHandler<WorkerCheckListDoneCommand, Result>
{
    public async Task<Result> Handle(WorkerCheckListDoneCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
            .Where(x => x.Id == request.ProjectId)
            .SingleAsync(cancellationToken);

        var checkList = await uow.ProjectCheckListItems
            .Where(x => x.CheckListCategory == request.Category && x.ParentId == request.CurrentStep)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        foreach (var item in checkList)
        {
            var requestItem = request.Items.Single(x => x.Id == item.ItemId);
            item.IsDone = requestItem.IsDone;
            item.DoneById = currentUserService.UserId;
            item.DoneTime = now;
        }

        if (checkList.TrueForAll(x => x.IsDone))
        {
            project.DesignerStepId = request.TargetStep;
        }

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}
