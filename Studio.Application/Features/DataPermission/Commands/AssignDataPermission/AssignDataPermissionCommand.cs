namespace Studio.Application.Features.DataPermission.Commands.AssignDataPermission;

public record AssignDataPermissionCommand(
     Guid UserRoleId,
List<AssignDataPermissionDto> Data
) : IRequest<Result>;
