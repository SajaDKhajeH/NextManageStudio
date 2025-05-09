namespace Studio.Domain.Entities;

public class Item : BaseEntity<Guid>
{
    public Category Category { get; set; }
    public short CategoryId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public short Priority { get; set; }
}
