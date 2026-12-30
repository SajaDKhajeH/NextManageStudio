using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;

namespace Studio.Application.Features.Permissions.Queries.GetMenus
{
    public class GetMenusHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService, Alerts.IAlertStore alerts) :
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
            // Designers and editors see the alerts of their own work without a permission, once the studio uses the Alert Center.
            if (currentUserService.Role is Domain.Enums.Roles.Designer or Domain.Enums.Roles.Editor)
            {
                pages = pages.Where(x => x.Id != (short)Pages.AlertCenter).ToList();
                if ((await alerts.PeekSettingsAsync(ct))?.Enabled == true)
                    pages.AddRange(await uow.Pages.Where(x => x.Id == (short)Pages.AlertCenter).ToListAsync(ct));
            }
            // The website pages exist for every studio but are only shown to those the platform gave the website.
            if (!await TenantFeatures.TenantFeatureStore.IsEnabledAsync(uow, Studio.Shared.Constants.TenantFeatureKeys.BookingWebsite, ct))
                pages = pages.Where(x => x.Id != (short)Pages.SiteRequests && x.Id != (short)Pages.SiteSettings).ToList();
            // Pay is the Admin's alone, whatever was granted.
            if (currentUserService.Role != Domain.Enums.Roles.Admin
                || !await TenantFeatures.TenantFeatureStore.IsEnabledAsync(uow, Studio.Shared.Constants.TenantFeatureKeys.StaffPay, ct))
                pages = pages.Where(x => x.Id != (short)Pages.StaffPay && x.Id != (short)Pages.StaffPayRates).ToList();
            return pages.Select(x => new MenusDto
            {
                Name = x.Name,
                Title = x.Title,
                Icon = x.Icon
            }).ToList();
        }
    }
}
