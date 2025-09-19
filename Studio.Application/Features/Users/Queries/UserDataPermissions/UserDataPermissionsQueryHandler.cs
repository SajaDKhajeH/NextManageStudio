using Studio.Application.Dtos;

namespace Studio.Application.Features.Users.Queries.UserDataPermissions
{
    public class UserDataPermissionsQueryHandler(IStudioUnitOfWork uow)
        : IRequestHandler<UserDataPermissionsQuery, Result<List<UserDataPermissionsDto>>>
    {
        public async Task<Result<List<UserDataPermissionsDto>>> Handle(UserDataPermissionsQuery request,
                                             CancellationToken cancellationToken)
        {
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

            var userPermissions = await uow.DataPermissions
                .Where(x => request.UserRoleId != null && x.UserRoleId == request.UserRoleId)
                .Select(x => new
                {
                    x.Id,
                    x.RowId,
                    x.CanView,
                    x.CanGoNext,
                    x.CanGoPre,
                    x.DiscountPercent
                }).ToListAsync(cancellationToken);

            var data = new List<UserDataPermissionsDto>();
            foreach (var item in items)
            {
                var d = new UserDataPermissionsDto
                {
                    RowId = item.Id,
                    Title = item.Title
                };
                var userPermission = userPermissions.SingleOrDefault(x => x.RowId == item.Id);
                if (userPermission != null)
                {
                    d.Id = userPermission.Id;
                    d.CanView = userPermission.CanView;
                    d.CanGoNext = userPermission.CanGoNext;
                    d.CanGoPre = userPermission.CanGoPre;
                    d.DiscountPercent = userPermission.DiscountPercent;
                }
                data.Add(d);
            }

            return Result<List<UserDataPermissionsDto>>.Ok(data);
        }
    }
}
