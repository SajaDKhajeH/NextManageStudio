namespace Studio.Domain.Entities.Projects;

public class ProjectCheckListItem
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public Guid ItemId { get; set; }
    public Item Item { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; }
    public DateTime CreationTime { get; set; }
    public Guid CreatedById { get; set; }
    public bool IsDone { get; set; }
    public string Description { get; set; }
}
