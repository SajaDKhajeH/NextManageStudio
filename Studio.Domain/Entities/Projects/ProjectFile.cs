namespace Studio.Domain.Entities.Projects;

public class ProjectFile
{
    public Guid Id { get; set; }
    public Guid? WorkerId { get; set; }
    public Guid? FileId { get; set; }
    public File File { get; set; }
    public User Worker { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
