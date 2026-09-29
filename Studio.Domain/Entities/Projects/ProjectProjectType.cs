namespace Studio.Domain.Entities.Projects;

public class ProjectProjectType : CreateableEntity
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public long ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
}
