using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker;

internal class StepHelper
{
    public static async Task<Result<long>> GetFirstStepAsync(
        long userRoleId,
        bool isAdmin,
        CheckListCategories category,
        IStudioUnitOfWork uow,
        CancellationToken cancellationToken)
    {
        var categoryId = (short)(  category == CheckListCategories.ProjectDesignerStep ? Categories.DesignerSteps :
                                    category == CheckListCategories.ProjectEditorStep ? Categories.EditorSteps :
                                    Categories.AlbumSteps);
        var setps = await uow.Items
                .Where(x => x.Active && x.CategoryId == categoryId)
                .OrderBy(x => x.Priority)
                .Select(x => x.Id)
                .ToListAsync(cancellationToken);

        if (!setps.Any())
        {
            string objectTitle =
                    category == CheckListCategories.ProjectDesignerStep ? "عکس" :
                    category == CheckListCategories.ProjectEditorStep ? "فیلم" :
                    category == CheckListCategories.ProjectAlbumStep ? "آلبوم" : "";
            return Result<long>.Failed($"ابتدا مراحل آماده سازی {objectTitle} را از اطلاعات پایه ثبت کنید");
        }

        var permissionCategory =
            category == CheckListCategories.ProjectDesignerStep ? DataPermissionCategories.DesignerSteps :
            category == CheckListCategories.ProjectAlbumStep ? DataPermissionCategories.AlbumSteps :
            DataPermissionCategories.EditorSteps;

        // One query for all permitted steps (was one blocking query per step).
        var permittedSteps = (await uow.DataPermissions
                .Where(x => setps.Contains(x.RowId) && x.Category == permissionCategory && x.UserRoleId == userRoleId && x.CanView)
                .Select(x => x.RowId)
                .ToListAsync(cancellationToken))
            .ToHashSet();

        // First permitted step in priority order.
        long firstStep = setps.FirstOrDefault(permittedSteps.Contains);
        if (firstStep == 0)
        {
            if (isAdmin)
            {
                firstStep = setps.First();
            }
            if (firstStep == 0)
            {
                return Result<long>.Failed("شما به هیچ مرحله ای دسترسی ندارید!");
            }
        }

        return Result<long>.Ok(firstStep);
    }
}