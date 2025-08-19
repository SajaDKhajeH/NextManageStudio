namespace Studio.Domain.Entities.Projects;

public class ProjectLog
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; }
    public string Text { get; set; }
    public DateTime CreationTime { get; set; }
    public Guid CreatedById { get; set; }
    public bool IsSuccess { get; set; }
    public string Action { get; set; }
}
