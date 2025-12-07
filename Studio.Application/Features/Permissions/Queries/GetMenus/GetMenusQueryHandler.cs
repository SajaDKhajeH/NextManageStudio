using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Permissions.Queries.GetMenus
{
    public class GetMenusHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) :
        IRequestHandler<GetMenusQuery, List<MenusDto>>
    {
        public async Task<List<MenusDto>> Handle(GetMenusQuery request, CancellationToken cancellationToken)
        {
            var pagesQuery = uow.Pages.Where(x => x.ShowOnMenu).AsQueryable();
            if (currentUserService.Role != Domain.Enums.Roles.Admin)
            {
                var userRoleId = currentUserService.UserRoleId;
                pagesQuery = pagesQuery.Where(x => x.Permissions.Any(y => y.UserRole.Id == userRoleId));
            }
            var pages = await pagesQuery.OrderBy(x => x.Priority).ToListAsync(cancellationToken);
            return pages.Select(x => new MenusDto
            {
                Name = x.Name,
                Title = x.Title,
                Icon = x.Icon
            }).ToList();
        }
    }
}
