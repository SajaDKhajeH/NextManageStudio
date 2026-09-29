using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

public class GetWorkerStepsQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUserService) : IRequestHandler<GetWorkerStepsQuery, Result<List<GetWorkerStepsDto>>>
{
    public async Task<Result<List<GetWorkerStepsDto>>> Handle(GetWorkerStepsQuery request, CancellationToken ct)
    {
        var role = (Domain.Enums.Roles)await uow.UserRoles.Where(x => x.Id == currentUserService.UserRoleId)
            .Select(x => x.RoleId)
            .SingleAsync(ct);

        short categoryId = 0;

        if (request.Category == CheckListCategories.ProjectDesignerStep)
        {
            var hasAccess = role ==
                Domain.Enums.Roles.Designer ||
                role == Domain.Enums.Roles.DesignSupervisor ||
                role == Domain.Enums.Roles.Admin ||
                role == Domain.Enums.Roles.Secretary;

            if (hasAccess)
                categoryId = (short)Categories.DesignerSteps;
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            var hasAccess = role ==
                Domain.Enums.Roles.Editor ||
                role == Domain.Enums.Roles.EditorSupervisor ||
                role == Domain.Enums.Roles.Admin ||
                role == Domain.Enums.Roles.Secretary;

            if (hasAccess)
                categoryId = (short)Categories.EditorSteps;
        }
        else if (request.Category == CheckListCategories.ProjectAlbumStep)
        {
            var hasAccess = role ==
                Domain.Enums.Roles.Editor ||
                role == Domain.Enums.Roles.EditorSupervisor ||
                role == Domain.Enums.Roles.Designer ||
                role == Domain.Enums.Roles.DesignSupervisor ||
                role == Domain.Enums.Roles.Admin ||
                role == Domain.Enums.Roles.Secretary;

            if (hasAccess)
                categoryId = (short)Categories.AlbumSteps;
        }

        if (categoryId == 0)
        {
            return Result<List<GetWorkerStepsDto>>.Failed("شما دسترسی لازم برای مشاهده اطلاعات این صفحه را ندارید!");
        }

        var items = await uow.Items
                        .Where(x => x.Active && x.CategoryId == categoryId)
                        .OrderBy(x => x.Priority)
                        .Select(x => new
                        {
                            x.Id,
                            x.Title,
                            x.Color,
                            x.Priority
                        }).ToListAsync(ct);

        if (!items.Any())
        {
            string title =
                    request.Category == CheckListCategories.ProjectDesignerStep ? "عکس" :
                    request.Category == CheckListCategories.ProjectEditorStep ? "فیلم" :
                    request.Category == CheckListCategories.ProjectAlbumStep ? "آلبوم" : "";

            return Result<List<GetWorkerStepsDto>>.Failed($"لطفاً ابتدا از اطلاعات پایه مراحل آماده سازی {title} را تعریف کنید");
        }

        bool isAdmin = role == Domain.Enums.Roles.Admin;
        var permissionCategory =
            request.Category == CheckListCategories.ProjectDesignerStep ? DataPermissionCategories.DesignerSteps :
            request.Category == CheckListCategories.ProjectEditorStep ? DataPermissionCategories.EditorSteps :
            request.Category == CheckListCategories.ProjectAlbumStep ? DataPermissionCategories.AlbumSteps :
            throw new Exception("invalid request.Category");

        var userPermissions = await uow.DataPermissions
                .Where(x =>
                    (x.UserRoleId == currentUserService.UserRoleId && x.Category == permissionCategory)
                    || isAdmin)
                .AsNoTracking()
                .Select(x => new
                {
                    x.Id,
                    x.RowId,
                    CanGoNext = isAdmin ? true : x.CanGoNext,
                    CanGoPre = isAdmin ? true : x.CanGoPre,
                    CanView = isAdmin ? true : x.CanView,
                }).ToListAsync(ct);


        var data = new List<GetWorkerStepsDto>();
        if (currentUserService.Role == Domain.Enums.Roles.Admin || currentUserService.Role == Domain.Enums.Roles.Secretary)
        {
            //do not need to add free projects step
        }
        else
        {
            //اگه طراح آلبوم نداشت
            data.Add(new GetWorkerStepsDto
            {
                Id = 0,
                Title = "پروژه های آزاد",
                CanGoNext = true,
                Color = "#ffff"
            });
        }

        foreach (var item in items)
        {
            var d = new GetWorkerStepsDto
            {
                Id = item.Id,
                Title = item.Title,
                Color = item.Color,
                Priority = item.Priority,
                CanGoNext = isAdmin,
                CanGoPre = isAdmin
            };
            if (!isAdmin)
            {
                var userPermission = userPermissions.SingleOrDefault(x => x.RowId == item.Id);
                if (userPermission != null)
                {
                    if (userPermission.CanView)
                    {
                        d.Id = userPermission.RowId;
                        d.CanGoNext = userPermission.CanGoNext;
                        d.CanGoPre = userPermission.CanGoPre;
                    }
                    else
                    {
                        continue;
                    }
                }
            }
            data.Add(d);
        }
        return Result<List<GetWorkerStepsDto>>.Ok(data);
    }
}
