namespace Studio.Application.Features.Roles.Commands.AssignRole
{
    public record AssignRoleCommand(
        Guid UserId,
        string[] RoleIds
      ) : IRequest<Result>;
}
