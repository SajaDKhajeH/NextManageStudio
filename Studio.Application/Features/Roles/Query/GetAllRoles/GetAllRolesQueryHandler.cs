namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public class GetAllRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllRolesQuery, List<GetAllRolesDto>>
{
    public async Task<List<GetAllRolesDto>> Handle(GetAllRolesQuery request, CancellationToken cancellationToken)
    {
        var userId = request.UserId.HasValue ? request.UserId.Value : Guid.Empty;
        var roles = await uow.Roles
            .Include(x => x.RoleUsers)
            .Select(x => new GetAllRolesDto
            {
                Title = x.Title,
                Id = x.Id,
                HasRole = userId == Guid.Empty ? false : x.RoleUsers.Any(y => y.Active && y.UserId == userId),
            }).ToListAsync(cancellationToken);

        return roles;
    }
}
