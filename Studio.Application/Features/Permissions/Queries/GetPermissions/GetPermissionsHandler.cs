using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Permissions.Queries.GetPermissions
{
    public class GetPermissionsHandler(IStudioUnitOfWork applicationUnitOfWork)
 : IRequestHandler<GetPermissionsQuery, List<PermissionsDto>>
    {
        private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

        public async Task<List<PermissionsDto>> Handle(GetPermissionsQuery request, CancellationToken cancellationToken = default)
        {
            var permissions = await _uow.Pages
                .AsNoTracking()
                .OrderBy(x => x.Priority)
                .Select(x => new PermissionsDto
                {
                    Id = x.Id,
                    Name = x.Name,
                    Title = x.Title,
                    HasPermission = x.Permissions.Any(y => y.UserId == request.UserId) // Inline condition
                })
                .ToListAsync(cancellationToken);
            return permissions;
        }
    }
}
