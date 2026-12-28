namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public class GetAllRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllRolesQuery, List<GetAllRolesDto>>
{
    public async Task<List<GetAllRolesDto>> Handle(GetAllRolesQuery request, CancellationToken ct)
    {
        var userId = request.UserId.HasValue ? request.UserId.Value : 0;
        var roles = await uow.Roles
            .Where(x => x.Active)
            .Select(x => new GetAllRolesDto
            {
                Id = x.Id,
                Name = x.Name,
                Title = x.Title,
                IsTeamColumn = x.IsTeamColumn,
                HasRole = userId == 0 ? false : x.RoleUsers.Any(y => y.Active && y.UserId == userId),
            }).ToListAsync(ct);

        // A role that was taken away from the studio stays listed for the people who have it, so that saving keeps it.
        var enabled = await TenantFeatures.TenantFeatureStore.EnabledKeysAsync(uow, ct);
        roles.ForEach(x => x.Available = RoleActivation.IsAvailable((Domain.Enums.Roles)x.Id, enabled));
        return roles.Where(x => x.Available || x.HasRole).ToList();
    }
}
