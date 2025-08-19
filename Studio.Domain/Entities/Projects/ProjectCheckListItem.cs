namespace Studio.Domain.Entities.Projects;

public class ProjectCheckListItem
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; }
    public int Priority { get; set; }
    public Guid ItemId { get; set; }
    public Item Item { get; set; }
    public CheckListCategories CheckListCategory { get; set; }
    /// <summary>
    /// can be
    /// projectid
    /// designerStepId
    /// editorStepId
    /// </summary>
    public Guid ParentId { get; set; }
    public DateTime? DoneTime { get; set; }
    public Guid? DoneById { get; set; }
    public User DoneBy { get; set; }
    public bool IsDone { get; set; }
    public string Description { get; set; }
}
