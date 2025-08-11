using Studio.Application.Common.Interfaces;
using Studio.Application.Features.BasicInfo.Queries.GetAllItemsDetailed;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Queries.GetWorkerSteps;

public class GetWorkerStepsQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) : IRequestHandler<GetWorkerStepsQuery, Result<List<GetWorkerStepsDto>>>
{
    public async Task<Result<List<GetWorkerStepsDto>>> Handle(GetWorkerStepsQuery request, CancellationToken cancellationToken)
    {
        var role = (Domain.Enums.Roles)await uow.UserRoles.Where(x => x.Id == currentUserService.UserRoleId)
            .Select(x => x.RoleId)
            .SingleAsync(cancellationToken);

        short categoryId = 0;

        var page = request.Page;
        if (page == Pages.DesignerSteps)
        {
            var hasAccess = role == Domain.Enums.Roles.Designer || role == Domain.Enums.Roles.DesignSupervisor || role == Domain.Enums.Roles.Admin;
            if (hasAccess)
                categoryId = (short)Categories.DesignerSteps;
        }
        else if (page == Pages.EditorSteps)
        {
            var hasAccess = role == Domain.Enums.Roles.Editor || role == Domain.Enums.Roles.EditorSupervisor || role == Domain.Enums.Roles.Admin;
            if (hasAccess)
                categoryId = (short)Categories.EditorSteps;
        }

        if (categoryId == 0)
        {
            return Result<List<GetWorkerStepsDto>>.Failed("شما دسترسی لازم برای مشاهده اطلاعات این صفحه را ندارید!");
        }

        var items = await uow.Items
                     .Where(x => x.Active && x.CategoryId == categoryId)
                     .OrderBy(x => x.Priority)
                     .ThenByDescending(x => x.CreationTime)
                    .Select(x => new GetAllItemsDetailedDto
                    {
                        Id = x.Id,
                        Title = x.Title,
                        Color = x.Color
                    }).ToListAsync(cancellationToken);

        if (!items.Any())
        {
            string title = page == Pages.DesignerSteps ? "عکس" : page == Pages.EditorSteps ? "فیلم" : "";
            return Result<List<GetWorkerStepsDto>>.Failed($"لطفاً ابتدا از اطلاعات پایه مراحل آماده سازی {title} را تعریف کنید");
        }

        var userPermissions = await uow.DataPermissions
                .Where(x => x.UserRoleId == currentUserService.UserRoleId && x.CanView)
                .Select(x => new
                {
                    x.Id,
                    x.RowId,
                    x.CanGoNext,
                    x.CanGoPre
                }).ToListAsync(cancellationToken);

        var data = new List<GetWorkerStepsDto>()
        {
            new GetWorkerStepsDto
            {
                Id = Guid.Empty,
                Title = "پروژه های آزاد",
                CanGoNext = true,
                Color = "#ffff"
            }
        };
        foreach (var item in items)
        {
            var d = new GetWorkerStepsDto
            {
                Id = item.Id,
                Title = item.Title,
                Color = item.Color
            };
            var userPermission = userPermissions.SingleOrDefault(x => x.RowId == item.Id);
            if (userPermission != null)
            {
                d.Id = userPermission.RowId;
                d.CanGoNext = userPermission.CanGoNext;
                d.CanGoPre = userPermission.CanGoPre;
            }
            data.Add(d);
        }
        return Result<List<GetWorkerStepsDto>>.Ok(data);
    }
}
