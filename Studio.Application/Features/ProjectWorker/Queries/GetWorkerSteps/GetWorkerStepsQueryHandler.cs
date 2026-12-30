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
                role == Domain.Enums.Roles.Admin ||
                role == Domain.Enums.Roles.Secretary;

            if (hasAccess)
                categoryId = (short)Categories.DesignerSteps;
        }
        else if (request.Category == CheckListCategories.ProjectEditorStep)
        {
            var hasAccess = role ==
                Domain.Enums.Roles.Editor ||
                role == Domain.Enums.Roles.Admin ||
                role == Domain.Enums.Roles.Secretary;

            if (hasAccess)
                categoryId = (short)Categories.EditorSteps;
        }
        else if (request.Category == CheckListCategories.ProjectAlbumStep)
        {
            var hasAccess = role ==
                Domain.Enums.Roles.Editor ||
                role == Domain.Enums.Roles.Designer ||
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
        var visible = (await StepAccess.VisibleAsync(uow, currentUserService.UserRoleId, isAdmin, request.Category.Value,
            items.Select(x => x.Id).ToList(), ct)).ToHashSet();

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
                Color = "#ffff"
            });
        }

        data.AddRange(items.Where(x => visible.Contains(x.Id)).Select(x => new GetWorkerStepsDto
        {
            Id = x.Id,
            Title = x.Title,
            Color = x.Color,
            Priority = x.Priority
        }));
        return Result<List<GetWorkerStepsDto>>.Ok(data);
    }
}
