using Studio.Application.Common.Interfaces;
using Studio.Domain.Extentions;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.ProjectWorker.Queries.GetAllWorkerDesc;

public class GetAllWorkerDescQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService)
    : IRequestHandler<GetAllWorkerDescQuery, Result<List<GetAllWorkerDescDto>>>
{
    public async Task<Result<List<GetAllWorkerDescDto>>> Handle(GetAllWorkerDescQuery request, CancellationToken cancellationToken)
    {
        #region Authorize
        if (!currentUserService.Role.IsStaffTeam())
        {
            const string UnAuthorizeText = "شما مجوز مشاهده توضیحات این پروژه را ندارید";
            if (currentUserService.Role.IsDesignTeam())
            {
                //TODO:
                //var designerId = currentUserService.UserId;
                //bool canAddDesc = await uow.Projects
                //    .Where(x => x.Id == request.ProjectId && x.DesignerId != null && x.DesignerId == designerId)
                //    .AnyAsync(cancellationToken);
                //if (!canAddDesc)
                //{
                //    return Result<List<GetAllWorkerDescDto>>.Failed(UnAuthorizeText);
                //}
            }
            else if (currentUserService.Role.IsEditorTeam())
            {
                //TODO:
                //var editorId = currentUserService.UserId;
                //bool canAddDesc = await uow.Projects
                //    .Where(x => x.Id == request.ProjectId && x.EditorId != null && x.EditorId == editorId)
                //    .AnyAsync(cancellationToken);
                //if (!canAddDesc)
                //{
                //    return Result<List<GetAllWorkerDescDto>>.Failed(UnAuthorizeText);
                //}
            }
            else
            {
                return Result<List<GetAllWorkerDescDto>>.Failed(UnAuthorizeText);
            }
        }

        #endregion

        var data = await uow.ProjectDescs
            .Join(uow.Users, p => p.CreatedById, u => u.Id, (p, u) => new { P = p, U = u })
            .Where(x => x.P.ProjectId == request.ProjectId)
            .OrderByDescending(x => x.P.CreationTime)
            .Select(x => new GetAllWorkerDescDto(
                x.P.Desc,
                $"{x.U.FirstName} {x.U.LastName}",
                x.P.CreationTime.ToShamsiWithTime()
                )
            )
            .ToListAsync(cancellationToken);

        return Result<List<GetAllWorkerDescDto>>.Ok(data);
    }
}
