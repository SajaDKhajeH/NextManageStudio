namespace Studio.Domain.Entities.Projects;

public class ProjectDesc : CreateableEntity
{
    public ProjectDesc(long projectId, string desc)
    {
        Desc = desc;
        ProjectId = projectId;
    }

    public string Desc { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
}
