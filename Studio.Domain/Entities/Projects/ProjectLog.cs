namespace Studio.Domain.Entities.Projects;

public class ProjectLog
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; }
    public Guid? DesignerStepId { get; set; }
    public Item DesignerStep { get; set; }
    public Guid? EditorStepId { get; set; }
    public Item EditorStep { get; set; }
    public Guid ProjectStatusId { get; set; }
    public ProjectStatus ProjectStatus { get; set; }
    public string Text { get; set; }
    public DateTime CreationTime { get; set; }
    public Guid CreatedById { get; set; }
}
