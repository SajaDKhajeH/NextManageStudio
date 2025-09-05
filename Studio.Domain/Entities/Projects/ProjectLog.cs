namespace Studio.Domain.Entities.Projects;

public class ProjectLog
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public string Text { get; set; }
    public DateTime CreationTime { get; set; }
    public long CreatedById { get; set; }
    public bool IsSuccess { get; set; }
    public string Action { get; set; }
}
