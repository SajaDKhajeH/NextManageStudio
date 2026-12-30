using Studio.Application.Dtos;
using Studio.Application.Features.ProjectWorker;

namespace Studio.Application.Features.Users.Queries.UserDataPermissions
{
    public class UserDataPermissionsQueryHandler(IStudioUnitOfWork uow)
        : IRequestHandler<UserDataPermissionsQuery, Result<List<UserDataPermissionsDto>>>
    {
        public async Task<Result<List<UserDataPermissionsDto>>> Handle(UserDataPermissionsQuery request,
                                             CancellationToken cancellationToken)
        {
            if (request.PermissionCategory is not { } category)
                return Result<List<UserDataPermissionsDto>>.Invalid("دسته بندی دسترسی مشخص نشده است");

            var dataCategory = (short)request.DataCategory;
            List<ItemComboBoxDto> items;
            if (request.PermissionCategory == Domain.Enums.DataPermissionCategories.ProjectStatus)
            {
                items = await uow.ProjectStatuses
                    .Where(x => x.Active)
                .Select(x => new ItemComboBoxDto
                {
                    Id = x.Id,
                    Title = x.Title
                }).ToListAsync(cancellationToken);
            }
            else
            {
                items = await uow.Items
                .Where(x => x.CategoryId == dataCategory && x.Active)
                .OrderBy(x => x.Priority)
                .Select(x => new ItemComboBoxDto
                {
                    Id = x.Id,
                    Title = x.Title
                }).ToListAsync(cancellationToken);
            }

            // APP-002: RowId points at a different table per category (items vs. project statuses), so the category must be
            // part of the lookup. One entry per row (the newest if legacy data has more).
            var userPermissions = request.UserRoleId is not { } userRoleId
                ? []
                : (await uow.DataPermissions
                    .AsNoTracking()
                    .Where(x => x.UserRoleId == userRoleId && x.Category == category)
                    .Select(x => new
                    {
                        x.Id,
                        x.RowId,
                        x.CanView,
                        x.DiscountPercent
                    }).ToListAsync(cancellationToken))
                    .GroupBy(x => x.RowId)
                    .Select(g => g.OrderByDescending(x => x.Id).First())
                    .ToList();
            var byRow = userPermissions.ToDictionary(x => x.RowId);

            // The window shows what the boards do, also for a step that has no stored tick yet.
            var visibleSteps = StepAccess.IsStepCategory(category)
                ? StepAccess.Visible(items.Select(x => x.Id).ToList(), byRow.ToDictionary(x => x.Key, x => x.Value.CanView)).ToHashSet()
                : [];

            var data = new List<UserDataPermissionsDto>();
            foreach (var item in items)
            {
                var d = new UserDataPermissionsDto
                {
                    RowId = item.Id,
                    Title = item.Title,
                    CanView = visibleSteps.Contains(item.Id)
                };
                if (byRow.TryGetValue(item.Id, out var userPermission))
                {
                    d.Id = userPermission.Id;
                    d.CanView = userPermission.CanView;
                    d.DiscountPercent = userPermission.DiscountPercent;
                }
                data.Add(d);
            }

            return Result<List<UserDataPermissionsDto>>.Ok(data);
        }
    }
}
