namespace Studio.Domain.Entities.Projects;

public class ProjectLog : CreateableEntity
{
    public int TenantId { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public string Text { get; set; }
    public bool IsSuccess { get; set; }
    public string Action { get; set; }
}
