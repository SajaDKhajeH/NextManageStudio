using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.ProjectWorker.Command.CreateWorkerDesc;

public class CreateWorkerDescCommandHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) :
    IRequestHandler<CreateWorkerDescCommand, Result>
{
    public async Task<Result> Handle(CreateWorkerDescCommand request, CancellationToken ct)
    {
        #region Authorize
        if (!currentUserService.Role.IsStaffTeam())
        {
            const string UnAuthorizeText = "شما مجوز ثبت توضیحات برای این پروژه را ندارید";
            if (currentUserService.Role.IsDesignTeam())
            {
                var designerId = currentUserService.UserId;
                bool canAddDesc = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Where(x => x.ProjectTimes.Any(pt => pt.PhotosActive && pt.Photos.Any(v => v.DesignerId == null || v.DesignerId == designerId)))
                    .AnyAsync(ct);
                if (!canAddDesc)
                {
                    return Result.Failed(UnAuthorizeText);
                }
            }
            else if (currentUserService.Role.IsEditorTeam())
            {
                var editorId = currentUserService.UserId;
                bool canAddDesc = await uow.Projects
                    .Where(x => x.Id == request.ProjectId)
                    .Where(x => x.ProjectTimes.Any(pt => pt.VideosActive && pt.Videos.Any(v => v.EditorId == null || v.EditorId == editorId)))
                    .AnyAsync(ct);
                if (!canAddDesc)
                {
                    return Result.Failed(UnAuthorizeText);
                }
            }
            else
            {
                return Result.Failed(UnAuthorizeText);
            }
        }

        #endregion

        var projectDesc = new ProjectDesc(request.ProjectId, request.Desc);
        uow.ProjectDescs.Add(projectDesc);

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
            return Result.Failed(result.Message);
        return Result.Ok();
    }
}
