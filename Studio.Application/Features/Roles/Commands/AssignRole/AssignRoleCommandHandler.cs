using Studio.Domain.Entities;

namespace Studio.Application.Features.Roles.Commands.AssignRole;

public class AssignRoleCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<AssignRoleCommand, Result>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<Result> Handle(AssignRoleCommand request, CancellationToken cancellationToken = default)
    {
        var user = await _uow.Users.FindAsync(request.UserId);
        user.Roles = request.Roles.Select(r => new Role
        {
            Id = (byte)Enum.Parse(typeof(Domain.Enums.Roles), r)
        }).ToList();
        var res = await _uow.SaveChangesAsync(cancellationToken);
        return res;
    }
}
