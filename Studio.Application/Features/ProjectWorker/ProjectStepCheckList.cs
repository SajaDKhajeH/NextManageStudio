using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker;

/// <summary>
/// Per-project checklist of a worker step (SEC-D02). Every lookup is keyed by <b>project and step</b>; before this,
/// rows were looked up by step only, so all projects passing a step shared (and ticked) the first project's rows.
/// </summary>
public static class ProjectStepCheckList
{
    /// <summary>The checklist rows of <paramref name="projectId"/> for <paramref name="stepId"/>.</summary>
    public static IQueryable<ProjectCheckListItem> ForProjectStep(
        this IQueryable<ProjectCheckListItem> query, long projectId, long stepId)
        => query.Where(x => x.ProjectId == projectId && x.ParentId == stepId);

    /// <summary>The project's current step for a worker category, or <c>null</c> when it has none.</summary>
    public static long? CurrentStepOf(Project project, CheckListCategories? category) => category switch
    {
        CheckListCategories.ProjectDesignerStep => project.DesignerStepId,
        CheckListCategories.ProjectEditorStep => project.EditorStepId,
        CheckListCategories.ProjectAlbumStep => project.AlbumDesignerStepId,
        _ => null
    };

    /// <summary>
    /// Loads the project's checklist for the step; when the project has none yet, creates its own copy from the
    /// step's active sub-items (added to the unit of work, not saved). <c>Created</c> tells the caller whether rows
    /// were added.
    /// </summary>
    public static async Task<(List<ProjectCheckListItem> Items, bool Created)> LoadOrCreateAsync(
        IStudioUnitOfWork uow, Project project, long stepId, CheckListCategories category, CancellationToken ct)
    {
        var items = await uow.ProjectCheckListItems
            .ForProjectStep(project.Id, stepId)
            .ToListAsync(ct);
        if (items.Count > 0)
            return (items, false);

        // Sub-items hang off the step through the SubItems navigation (shadow FK "ItemId"), not Item.ParentId
        // (that one links halls to locations). Deactivated sub-items are kept only for history, not for new checklists.
        items = await uow.Items
            .Where(x => x.Id == stepId)
            .SelectMany(x => x.SubItems)
            .Where(x => x.Active)
            .Select(x => new ProjectCheckListItem
            {
                TenantId = project.TenantId,
                ProjectId = project.Id,
                ParentId = stepId,
                CheckListCategory = category,
                ItemId = x.Id,
                Priority = x.Priority,
                Title = x.Title
            })
            .ToListAsync(ct);

        if (items.Count > 0)
            uow.ProjectCheckListItems.AddRange(items);

        return (items, items.Count > 0);
    }
}
