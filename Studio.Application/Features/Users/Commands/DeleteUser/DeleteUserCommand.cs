namespace Studio.Application.Features.Users.Commands.DeleteUser
{
    public record DeleteUserCommand(Guid UserId) : IRequest<Result>;
}
