namespace Studio.Domain.Entities.Projects;

public class ProjectDesc : BaseTenantEntity // DOM-01: TenantId backfilled from the project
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
