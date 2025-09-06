using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.GetAllUsersRoles;

public class GetAllUsersRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllUsersRolesQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllUsersRolesQuery request, CancellationToken cancellationToken)
    {
        // Precompute role ID arrays to avoid enum casts in SQL
        var showRoleIds = request.ShowRoles?.Select(r => (int)r).ToArray();
        var skipRoleIds = request.SkipRoles?.Select(r => (int)r).ToArray();

        var query = uow.UserRoles
            .AsNoTracking()
            .Where(x => x.Active);

        // Apply "include" filter if provided
        if (showRoleIds is { Length: > 0 })
        {
            query = query.Where(x => showRoleIds.Contains(x.RoleId));
        }

        // Apply "exclude" filter if provided
        if (skipRoleIds is { Length: > 0 })
        {
            query = query.Where(x => !skipRoleIds.Contains(x.RoleId));
        }

        var users = await query
            .Select(x => new ItemComboBoxDto
            {
                Id = x.Id, // If you want unique users, consider using x.UserId instead
                Title = $"{x.User.FirstName} {x.User.LastName} ({x.Role.Title})"
            }).ToListAsync(cancellationToken);

        return users;

    }
}