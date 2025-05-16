namespace Studio.Application.Features.Users.Commands.DeleteUser;

public class DeleteUserCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<DeleteUserCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result> Handle(DeleteUserCommand request, CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.FindAsync(request.Id);
        _uow.Users.Remove(user);
        return await _uow.SaveChangesAsync(cancellationToken);
    }
}
