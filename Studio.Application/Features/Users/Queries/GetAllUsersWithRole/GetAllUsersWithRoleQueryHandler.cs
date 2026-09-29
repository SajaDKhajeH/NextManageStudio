namespace Studio.Application.Features.Users.Queries.GetAllUsersWithRole;

public class GetAllUsersWithRoleQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersWithRoleQuery, List<GetAllUsersWithRoleDto>>
{
    public async Task<List<GetAllUsersWithRoleDto>> Handle(GetAllUsersWithRoleQuery request, CancellationToken ct)
    {
        return await uow.UserRoles
            .Include(x => x.User)
            .Select(x => new GetAllUsersWithRoleDto
            (
                x.Id,
                x.UserId,
                $"{x.User.FirstName} {x.User.LastName}",
                new Role(x.RoleId, x.Role.Title)
             )).ToListAsync(ct);

    }
}