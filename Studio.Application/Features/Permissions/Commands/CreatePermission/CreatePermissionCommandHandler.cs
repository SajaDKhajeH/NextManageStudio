using Studio.Application.Common;
using Studio.Domain.Entities.Permissions;

namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public class CreatePermissionCommandHandler
      : IRequestHandler<CreatePermissionCommand, Result>
{
    private readonly IStudioUnitOfWork _unitOfWork;

    public CreatePermissionCommandHandler(IStudioUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<Result> Handle(CreatePermissionCommand request,
                                           CancellationToken cancellationToken)
    {
        var permission = new Permission
        {
            //PageId = request.PageId,
            //PersonId = request.PersonId,
            //CauserId = request.CauserId,
            //CreationTime = DateTime.UtcNow
        };

        _unitOfWork.Permissions.Add(permission);

        var result = await _unitOfWork.SaveChangesAsync(cancellationToken);
        return result;
    }
}
