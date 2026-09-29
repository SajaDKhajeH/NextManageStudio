namespace Studio.Domain.Entities.Tags;

public class Tag : BaseEntity
{
    public string Title { get; set; }
    public short Priority { get; set; }
    public long GroupId { get; set; }
    public TagGroup Group { get; set; }
    public ICollection<FamilyTag> FamilyTags { get; set; }
    public ICollection<ProjectTag> ProjectTags { get; set; }
}
