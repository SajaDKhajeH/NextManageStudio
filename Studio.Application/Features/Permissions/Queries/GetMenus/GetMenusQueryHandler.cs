using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.Permissions.Queries.GetMenus
{
    public class GetMenusHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) :
        IRequestHandler<GetMenusQuery, List<MenusDto>>
    {
        public async Task<List<MenusDto>> Handle(GetMenusQuery request, CancellationToken ct)
        {
            var pagesQuery = uow.Pages.Where(x => x.ShowOnMenu).AsQueryable();
            if (currentUserService.Role != Domain.Enums.Roles.Admin)
            {
                var userRoleId = currentUserService.UserRoleId;
                pagesQuery = pagesQuery.Where(x => x.Permissions.Any(y => y.UserRole.Id == userRoleId));
            }
            var pages = await pagesQuery.OrderBy(x => x.Priority).ToListAsync(ct);
            if (!pages.Any())
            {
                if (currentUserService.Role.IsDesignTeam())
                {
                    pages = await uow.Pages
                        .Where(x => x.ShowOnMenu)
                        .Where(x => x.Id == (short)Pages.AlbumSteps || x.Id == (short)Pages.DesignerSteps)
                        .ToListAsync(ct);

                }
            }
            return pages.Select(x => new MenusDto
            {
                Name = x.Name,
                Title = x.Title,
                Icon = x.Icon
            }).ToList();
        }
    }
}
