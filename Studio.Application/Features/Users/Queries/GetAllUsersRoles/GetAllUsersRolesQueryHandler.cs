using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsersRoles;

public class GetAllUsersRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersRolesQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllUsersRolesQuery request, CancellationToken ct)
    {
        var showRoleIds = request.ShowRoles?.Select(r => (int)r).ToArray();
        var skipRoleIds = request.SkipRoles?.Select(r => (int)r).ToArray();

        var query = uow.UserRoles
            .AsNoTracking()
            .Where(x => x.Active);

        if (showRoleIds is { Length: > 0 })
        {
            query = query.Where(x => showRoleIds.Contains(x.RoleId));
        }

        if (skipRoleIds is { Length: > 0 })
        {
            query = query.Where(x => !skipRoleIds.Contains(x.RoleId));
        }

        var users = await query
            .Select(x => new ItemComboBoxDto
            {
                Id = x.RoleId,
                Title = x.Role.Title
            }).Distinct().ToListAsync(ct);

        return users;

    }
}