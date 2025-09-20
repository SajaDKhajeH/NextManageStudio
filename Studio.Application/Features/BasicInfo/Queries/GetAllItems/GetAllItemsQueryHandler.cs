using Studio.Application.Common.Interfaces;
using Studio.Application.Dtos;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Items.Queries.GetAllItems;

public class GetAllItemsQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentUserService currentUserService
    ) : IRequestHandler<GetAllItemsQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllItemsQuery request, CancellationToken ct)
    {
        var items = await uow.Items
         .AsNoTracking()
         .Where(x => x.Active && x.CategoryId == request.CategoryId)
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(x => new ItemComboBoxDto
        {
            Id = x.Id,
            Title = x.Title
        }).ToListAsync(ct);

        if (request.CategoryId == (short)Categories.ProjectType)
        {
            if (currentUserService.Role != Domain.Enums.Roles.Admin)
            {
                var userRoleId = currentUserService.UserRoleId;
                var ptojectTypesHasAccess = await uow.DataPermissions
                    .AsNoTracking()
                    .Where(x => x.UserRoleId == userRoleId && x.Category == DataPermissionCategories.ProjectType)
                    .Select(x => new { x.RowId, x.CanView })
                    .ToListAsync(ct);

                items = items
                    .Where(x => ptojectTypesHasAccess.Any(y => y.RowId == x.Id && y.CanView))
                    .ToList();
            }
        }


        return items;
    }
}