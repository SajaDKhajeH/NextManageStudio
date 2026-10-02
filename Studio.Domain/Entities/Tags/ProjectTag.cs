using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities.Tags;

public class ProjectTag : BaseTenantEntity
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public long TagId { get; set; }
    public Tag Tag { get; set; }
}
