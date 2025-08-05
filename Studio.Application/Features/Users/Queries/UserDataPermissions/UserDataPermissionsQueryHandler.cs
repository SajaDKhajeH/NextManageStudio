namespace Studio.Application.Features.Users.Queries.UserDataPermissions
{
    public class UserDataPermissionsQueryHandler(IStudioUnitOfWork uow)
        : IRequestHandler<UserDataPermissionsQuery, Result<List<UserDataPermissionsDto>>>
    {
        public async Task<Result<List<UserDataPermissionsDto>>> Handle(UserDataPermissionsQuery request,
                                             CancellationToken cancellationToken = default)
        {
            var dataCategory = (short)request.DataCategory;
            var items = await uow.Items
                .Where(x => x.CategoryId == dataCategory)
                .Select(x => new
                {
                    x.Id,
                    x.Title
                }).ToListAsync(cancellationToken);

            var userPermissions = await uow.DataPermissions
                .Where(x => request.UserRoleId != null && x.UserRoleId == request.UserRoleId)
                .Select(x => new
                {
                    x.Id,
                    x.RowId,
                    x.CanView,
                    x.CanGoNext,
                    x.CanGoPre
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
                }
                data.Add(d);
            }

            return Result<List<UserDataPermissionsDto>>.Ok(data);
        }
    }
}
