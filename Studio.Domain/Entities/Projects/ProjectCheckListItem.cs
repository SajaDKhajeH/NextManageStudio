namespace Studio.Domain.Entities.Projects;

public class ProjectCheckListItem
{
    public long Id { get; set; }
    public string Title { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public int Priority { get; set; }
    public long ItemId { get; set; }
    public Item Item { get; set; }
    public CheckListCategories CheckListCategory { get; set; }
    /// <summary>
    /// can be
    /// projectid
    /// designerStepId
    /// editorStepId
    /// </summary>
    public long ParentId { get; set; }
    public DateTime? DoneTime { get; set; }
    public long? DoneById { get; set; }
    public User DoneBy { get; set; }
    public bool IsDone { get; set; }
    public string Description { get; set; }
}
