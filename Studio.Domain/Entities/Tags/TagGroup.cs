namespace Studio.Domain.Entities.Tags;

public class TagGroup : BaseEntity
{
    public string Title { get; set; }
    public string Color { get; set; }
    public short Priority { get; set; }
    public TagGroupTypes TagGroupType { get; set; }
    public ICollection<Tag> Tags { get; set; }
}