namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public record CreatePermissionCommand(
    short[] PageIds,
    Guid PersonId
) : IRequest<Result>;