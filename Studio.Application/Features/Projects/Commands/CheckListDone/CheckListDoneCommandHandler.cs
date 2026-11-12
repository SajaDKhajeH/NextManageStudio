using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Projects.Commands.CheckListDone;

public class CheckListDoneCommandHandler(IStudioUnitOfWork uow,ICurrentUserService currentUserService,
    Features.Projects.IProjectAccessService projectAccess) : IRequestHandler<CheckListDoneCommand, Result>
{
    public async Task<Result> Handle(CheckListDoneCommand request, CancellationToken ct)
    {
        // SEC-P04: project-type access (explicit deny, Admins unrestricted) — same rule for every project command.
        foreach (var projectId in new[] { request.ProjectId })
        {
            var access = await projectAccess.CanAccessProjectAsync(projectId, ct);
            if (!access.Success)
                return access;
        }

        var project = await uow.Projects
                .Include(x => x.CheckLists)
                .Where(x => x.Id == request.ProjectId)
                .SingleOrDefaultAsync(ct);

        if (project == null)
        {
            return Result.Failed("پروژه ای با این شناسه یافت نشد");
        }

        var now = DateTime.Now;
        foreach (var item in project.CheckLists)
        {
            var requestItem = request.Items.Single(x => x.Id == item.ItemId);
            item.IsDone = requestItem.IsDone;
            item.DoneById = currentUserService.UserId;
            item.DoneTime = now;
        }

        uow.Projects.Update(project);

     
        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);

        return Result.Ok();
    }
}
