namespace Studio.Application.Features.Roles.Query.GetAllRoles;

public class GetAllRolesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllRolesQuery, List<GetAllRolesDto>>
{
    public async Task<List<GetAllRolesDto>> Handle(GetAllRolesQuery request, CancellationToken ct)
    {
        var userId = request.UserId.HasValue ? request.UserId.Value : 0;
        var roles = await uow.Roles
            .Where(x => x.Active || x.Id >= Domain.Extentions.RoleExtentions.FirstCustomId)
            .Select(x => new GetAllRolesDto
            {
                Id = x.Id,
                Name = x.Name,
                Title = x.Title,
                IsCustom = x.Id >= Domain.Extentions.RoleExtentions.FirstCustomId,
                HasRole = userId == 0 ? false : x.RoleUsers.Any(y => y.Active && y.UserId == userId),
            }).ToListAsync(ct);

        // A role that was taken away from the studio, or an added one that was retired, stays listed for the people who
        // have it, so that saving keeps it.
        var available = (await RoleActivation.AvailableAsync(uow, ct)).Select(x => x.Id).ToHashSet();
        var team = (await RoleActivation.TeamAsync(uow, ct)).Select(x => x.Id).ToHashSet();
        roles.ForEach(x => (x.Available, x.IsTeamColumn) = (available.Contains(x.Id), team.Contains(x.Id)));
        return roles.Where(x => x.Available || x.HasRole).ToList();
    }
}
