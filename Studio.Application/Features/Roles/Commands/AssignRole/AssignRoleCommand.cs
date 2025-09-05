namespace Studio.Application.Features.Roles.Commands.AssignRole;

public record AssignRoleCommand(
    long UserId,
    string[] RoleIds
  ) : IRequest<Result>;
