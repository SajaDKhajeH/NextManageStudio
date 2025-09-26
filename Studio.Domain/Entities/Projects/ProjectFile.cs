namespace Studio.Domain.Entities.Projects;

public class ProjectFile : CreateableEntity
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public ProjectFileTypes ProjectFileType { get; set; }
    public long? WorkerId { get; set; }
    public long? FileId { get; set; }
    public File File { get; set; }
    public long? WorkerFileId { get; set; }
    public File WorkerFile { get; set; }
    public User Worker { get; set; }
    public string Title { get; set; }
    public string Description { get; set; }
}
