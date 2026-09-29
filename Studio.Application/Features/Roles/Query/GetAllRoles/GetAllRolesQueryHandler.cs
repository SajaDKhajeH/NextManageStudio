namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public class GetAllRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllRolesQuery, List<GetAllRolesDto>>
{
    public async Task<List<GetAllRolesDto>> Handle(GetAllRolesQuery request, CancellationToken ct)
    {
        var userId = request.UserId.HasValue ? request.UserId.Value : 0;
        var roles = await uow.Roles
            .Include(x => x.RoleUsers)
            .Select(x => new GetAllRolesDto
            {
                Id = x.Id,
                Name = x.Name,
                Title = x.Title,
                HasRole = userId == 0 ? false : x.RoleUsers.Any(y => y.Active && y.UserId == userId),
            }).ToListAsync(ct);

        return roles;
    }
}
