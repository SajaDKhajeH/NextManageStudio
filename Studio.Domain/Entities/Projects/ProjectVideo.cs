using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectVideo : BaseEntity
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public string Title { get; set; }
    public int VideoDuration { get; set; }
    public int VideoLength { get; set; }
    public long? EditorId { get; set; }
    public User Editor { get; set; }
    public long? ClipTypeId { get; set; }
    public Item ClipItem { get; set; }
    public string Description { get; set; }
    public static ProjectVideo Create(CreateProjectVideoDto video)
    {
        return new ProjectVideo
        {
            Id = video.Id,
            TenantId = video.TenantId,
            ProjectTimeId = video.ProjectTimeId,
            Title = video.Title,
            VideoDuration = video.VideoDuration,
            VideoLength = video.VideoLength,
            EditorId = video.EditorId,
            ClipTypeId = video.ClipTypeId,
            Description = video.Description
        };
    }




    public override bool Equals(object obj)
    {
        if (obj is not ProjectVideo other) return false;
        return Id == other.Id &&
               Title == other.Title &&
               VideoDuration == other.VideoDuration &&
               VideoLength == other.VideoLength &&
               EditorId == other.EditorId &&
               ClipTypeId == other.ClipTypeId &&
               Description == other.Description;
    }
    public override int GetHashCode() => HashCode.Combine(Id, Title, VideoDuration, ClipTypeId);

}
