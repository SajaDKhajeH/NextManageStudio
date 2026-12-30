using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker;

/// <summary>
/// Who may use which step of the photo, film and album boards. One tick decides: whoever sees a step also moves cards out of
/// it, forward and back. A step without a stored tick (added after the access was set) is open to those who already have a
/// step of that board; who has none has no access to the board.
/// </summary>
public static class StepAccess
{
    public static DataPermissionCategories PermissionCategory(CheckListCategories category) => category switch
    {
        CheckListCategories.ProjectDesignerStep => DataPermissionCategories.DesignerSteps,
        CheckListCategories.ProjectEditorStep => DataPermissionCategories.EditorSteps,
        CheckListCategories.ProjectAlbumStep => DataPermissionCategories.AlbumSteps,
        _ => throw new ArgumentOutOfRangeException(nameof(category), category, null)
    };

    public static bool IsStepCategory(DataPermissionCategories category)
        => category is DataPermissionCategories.DesignerSteps or DataPermissionCategories.EditorSteps or DataPermissionCategories.AlbumSteps;

    /// <param name="stepIds">The active steps of one board, in order.</param>
    /// <param name="ticks">The stored «مشاهده» of a user-role, by step id.</param>
    public static List<long> Visible(IReadOnlyCollection<long> stepIds, IReadOnlyDictionary<long, bool> ticks)
        => stepIds.Any(x => ticks.GetValueOrDefault(x))
            ? stepIds.Where(x => ticks.GetValueOrDefault(x, true)).ToList()
            : [];

    /// <summary>The steps of <paramref name="stepIds"/> this user-role may use; an Admin uses all.</summary>
    public static async Task<List<long>> VisibleAsync(
        IStudioUnitOfWork uow, long userRoleId, bool isAdmin, CheckListCategories category, IReadOnlyCollection<long> stepIds, CancellationToken ct)
    {
        if (isAdmin)
            return [.. stepIds];

        var permissionCategory = PermissionCategory(category);
        var ticks = await uow.DataPermissions.AsNoTracking()
            .Where(x => x.UserRoleId == userRoleId && x.Category == permissionCategory)
            .Select(x => new { x.Id, x.RowId, x.CanView })
            .ToListAsync(ct);
        return Visible(stepIds, ticks.OrderBy(x => x.Id).GroupBy(x => x.RowId).ToDictionary(x => x.Key, x => x.Last().CanView));
    }
}
