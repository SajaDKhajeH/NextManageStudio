using Studio.Domain.Entities;

namespace Studio.Application.Features.Roles.Commands.AssignRole;

public class AssignRoleCommandHandler(IStudioUnitOfWork uow, Users.StaffManagement.IStaffManagementGuard guard)
: IRequestHandler<AssignRoleCommand, Result>
{
    public async Task<Result> Handle(AssignRoleCommand request, CancellationToken ct)
    {
        // The validator guarantees defined role names.
        var requestedRoles = request.RoleIds.Select(Enum.Parse<Domain.Enums.Roles>).Distinct().ToList();

        // SEC-A03: no self, a Secretary cannot touch or grant Admin/Secretary, keep one active Admin.
        var allowed = await guard.CanAssignRolesAsync(request.UserId, requestedRoles, ct);
        if (!allowed.Success)
            return allowed;

        var user = await uow.Users
            .Include(x => x.UserRoles)
            .Where(x => x.Id == request.UserId)
            .SingleAsync(ct);

        // A role that needs activation is only given in a studio that has it; a person who already has it may keep it.
        var enabled = await TenantFeatures.TenantFeatureStore.EnabledKeysAsync(uow, ct);
        if (requestedRoles.Any(r => !RoleActivation.IsAvailable(r, enabled)
                                    && !user.UserRoles.Any(x => x.Active && x.RoleId == (byte)r)))
            return Result.Invalid(RoleActivation.UnavailableMessage);

        foreach (var role in user.UserRoles)
        {
            if (!request.RoleIds.Any(x => (byte)Enum.Parse(typeof(Domain.Enums.Roles), x) == role.RoleId))
            {
                role.Active = false;
            }
        }
        foreach (var requestRole in request.RoleIds)
        {
            var role = user.UserRoles.SingleOrDefault(x => (byte)Enum.Parse(typeof(Domain.Enums.Roles), requestRole) == x.RoleId);
            if (role == null)
            {
                var added = new UserRole
                {
                    RoleId = (byte)Enum.Parse(typeof(Domain.Enums.Roles), requestRole),
                    UserId = request.UserId,
                    Active = true,
                    TenantId = user.TenantId
                };
                user.UserRoles.Add(added);

                // A new secretary gets the customer profile by default; it can be revoked like any page grant.
                if (added.RoleId == (byte)Domain.Enums.Roles.Secretary)
                    uow.Permissions.Add(new Domain.Entities.Permissions.Permission
                    {
                        UserRole = added,
                        PageId = (short)Domain.Enums.Pages.CustomerProfile,
                        TenantId = user.TenantId
                    });
                // ... and the booking-website requests inbox (it only shows when the studio has the website feature).
                if (added.RoleId == (byte)Domain.Enums.Roles.Secretary)
                    uow.Permissions.Add(new Domain.Entities.Permissions.Permission
                    {
                        UserRole = added,
                        PageId = (short)Domain.Enums.Pages.SiteRequests,
                        TenantId = user.TenantId
                    });
            }
            else
            {
                role.Active = true;
            }
        }

        var res = await uow.SaveChangesAsync(ct);
        return res;
    }
}
