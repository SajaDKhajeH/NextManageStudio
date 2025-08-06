namespace Studio.Application.Features.Permissions.Queries.GetPermissions;

public class GetPermissionsHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetPermissionsQuery, List<PermissionsDto>>
{
    public async Task<List<PermissionsDto>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken = default)
    {
        var permissions = await uow.Pages
            .AsNoTracking()
            .OrderBy(x => x.Priority)
            .Select(x => new PermissionsDto
            {
                Id = x.Id,
                Name = x.Name,
                Title = x.Title,
                HasPermission = x.Permissions.Any(y => y.UserRoleId == request.UserRoleId)
            })
            .ToListAsync(cancellationToken);
        return permissions;
    }
}
