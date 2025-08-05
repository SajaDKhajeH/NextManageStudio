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

        foreach (var role in user.UserRoles)
        {
            if (!request.RoleIds.Any(x => (byte)Enum.Parse(typeof(Domain.Enums.Roles), x) == role.RoleId))
            {
                role.Active = false;
            }
            uow.UserRoles.Update(role);
        }
        foreach (var requestRole in request.RoleIds)
        {
            var role = user.UserRoles.SingleOrDefault(x => (byte)Enum.Parse(typeof(Domain.Enums.Roles), requestRole) == x.RoleId);
            if (role == null)
            {
                user.UserRoles.Add(new UserRole
                {
                    RoleId = (byte)Enum.Parse(typeof(Domain.Enums.Roles), requestRole),
                    UserId = request.UserId,
                    Active = true,
                    TenantId = user.TenantId
                });
            }
            else
            {
                role.Active = true;
                uow.UserRoles.Update(role);
            }
        }
       
        var res = await uow.SaveChangesAsync(cancellationToken);
        return res;
    }
}
