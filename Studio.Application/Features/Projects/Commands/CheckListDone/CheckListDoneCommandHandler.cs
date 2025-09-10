using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Projects.Commands.CheckListDone;

public class CheckListDoneCommandHandler(IStudioUnitOfWork uow,ICurrentUserService currentUserService) : IRequestHandler<CheckListDoneCommand, Result>
{
    public async Task<Result> Handle(CheckListDoneCommand request, CancellationToken cancellationToken)
    {
        var project = await uow.Projects
                .Include(x => x.CheckLists)
                .Where(x => x.Id == request.ProjectId)
                .SingleOrDefaultAsync(cancellationToken);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد");
        }

        var now = DateTime.UtcNow;
        foreach (var item in project.CheckLists)
        {
            var requestItem = request.Items.Single(x => x.Id == item.ItemId);
            item.IsDone = requestItem.IsDone;
            item.DoneById = currentUserService.UserId;
            item.DoneTime = now;
        }

        uow.Projects.Update(project);

     
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}
