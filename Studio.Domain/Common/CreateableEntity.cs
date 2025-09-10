namespace Studio.Domain.Common;

public abstract class CreateableEntity
{
    public long Id { get; set; }
    public DateTime CreationTime { get; set; }
    public long CreatedById { get; set; }
    public User CreatedBy { get; set; }
}
