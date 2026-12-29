namespace Studio.Application.Features.Users.Queries.GetAllUsersWithRole;

public class GetAllUsersWithRoleQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersWithRoleQuery, List<GetAllUsersWithRoleDto>>
{
    public async Task<List<GetAllUsersWithRoleDto>> Handle(GetAllUsersWithRoleQuery request, CancellationToken ct)
    {
        // The shift picker: people who work here now, in the roles the studio has.
        var available = (await Roles.RoleActivation.AvailableAsync(uow, ct)).Select(x => x.Id).ToList();
        return await uow.UserRoles
            .Where(x => x.Active && x.User.Active && available.Contains(x.RoleId))
            .Select(x => new GetAllUsersWithRoleDto
            (
                x.Id,
                x.UserId,
                $"{x.User.FirstName} {x.User.LastName}",
                new Role(x.RoleId, x.Role.Title)
             )).ToListAsync(ct);
    }
}
