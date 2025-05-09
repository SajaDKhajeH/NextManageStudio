namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public record CreatePermissionCommand(
    short PageId,
    Guid PersonId
) : IRequest<Result<Guid>>;