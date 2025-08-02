using Studio.Domain.Entities;

namespace Studio.Application.Features.Roles.Commands.AssignRole;

public class AssignRoleCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<AssignRoleCommand, Result>
{
    public async Task<Result> Handle(AssignRoleCommand request, CancellationToken cancellationToken = default)
    {
        var user = await uow.Users
            .Include(x => x.UserRoles)
            .Where(x => x.Id == request.UserId)
            .SingleAsync(cancellationToken);
        user.UserRoles = request.RoleIds.Select(r => new UserRole
        {
            RoleId = (byte)Enum.Parse(typeof(Domain.Enums.Roles), r),
            UserId = request.UserId
        }).ToList();
        uow.Users.Update(user);
        var res = await uow.SaveChangesAsync(cancellationToken);
        return res;
    }
}
