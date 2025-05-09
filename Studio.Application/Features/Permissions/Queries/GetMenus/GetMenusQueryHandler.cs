using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Permissions.Queries.GetMenus
{
    public class GetMenusHandler(IStudioUnitOfWork applicationUnitOfWork, ICurrentUserService currentUserService)
 : IRequestHandler<GetMenusQuery, List<MenusDto>>
    {
        private readonly IStudioUnitOfWork _uow = applicationUnitOfWork;

        public async Task<List<MenusDto>> Handle(GetMenusQuery request, CancellationToken cancellationToken = default)
        {
            var pagesQuery = _uow.Pages.Where(x => x.ShowOnMenu).AsQueryable();
            if (!currentUserService.Roles.Any(x => x == Domain.Enums.Roles.Admin))
            {
                var userId = currentUserService.UserId;
                pagesQuery = pagesQuery.Where(x => x.Permissions.Any(y => y.User.Id == userId));
            }
            var pages = await pagesQuery.OrderBy(x => x.Priority).ToListAsync(cancellationToken);
            return pages.Select(x => new MenusDto
            {
                Name = x.Name,
                Title = x.Title
            }).ToList();
        }
    }
}
