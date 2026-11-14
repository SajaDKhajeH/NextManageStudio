namespace Studio.Domain.Entities.Projects;

/// <summary>
/// One checklist entry of one project for one worker step (SEC-D02). Rows are owned by <see cref="ProjectId"/> and
/// tenant-scoped (<see cref="BaseTenantEntity"/>: query filter + <c>TenantIntegrityInterceptor</c>); a project gets its
/// own copy of a step's checklist the first time it needs it — rows are never shared between projects.
/// </summary>
public class ProjectCheckListItem : BaseTenantEntity
{
    public string Title { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public int Priority { get; set; }

    /// <summary>The checklist entry: a sub-item of the step item (<see cref="ParentId"/>).</summary>
    public long ItemId { get; set; }
    public Item Item { get; set; }
    public CheckListCategories CheckListCategory { get; set; }

    /// <summary>
    /// Id of the worker <b>step</b> item (designer / editor / album step) this entry belongs to — the step the project
    /// is leaving when the checklist is shown. Always used together with <see cref="ProjectId"/>.
    /// </summary>
    public long ParentId { get; set; }
    public DateTime? DoneTime { get; set; }
    public long? DoneById { get; set; }
    public User DoneBy { get; set; }
    public bool IsDone { get; set; }
    public string Description { get; set; }
}
