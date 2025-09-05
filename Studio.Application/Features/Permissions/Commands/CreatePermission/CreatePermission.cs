namespace Studio.Application.Features.Permissions.Commands.CreatePermission;

public record CreatePermissionCommand(
    short[] PageIds,
    long UserRoleId
) : IRequest<Result>;