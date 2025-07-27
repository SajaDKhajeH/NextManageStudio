namespace Studio.Domain.Entities.Projects;

public class ProjectStatus : BaseEntity<Guid>
{
    public string Title { get; set; }
    public string Description { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
    public string Color { get; set; }
    public ProjectStatuses StepKey { get; set; }
}
