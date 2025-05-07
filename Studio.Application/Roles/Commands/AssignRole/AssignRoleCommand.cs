namespace Studio.Application.Roles.Commands.AssignRole
{
    public record AssignRoleCommand(
        Guid UserId,
        string[] Roles
      ) : IRequest<Result>;
}
