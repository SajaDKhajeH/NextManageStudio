namespace Studio.Domain.Entities.Projects;

public class ProjectLog : BaseTenantEntity
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public LogTypes LogType { get; set; }
    public string Text { get; set; }
    public bool IsSuccess { get; set; }
}
