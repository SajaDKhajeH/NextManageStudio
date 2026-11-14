namespace Studio.Domain.Entities.Projects;

public class ProjectProjectType : BaseTenantEntity // DOM-01: TenantId backfilled from the project
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public long ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
}
