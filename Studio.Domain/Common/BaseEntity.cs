namespace Studio.Domain.Common;

public abstract class BaseEntity<T> : BaseEntity
{
    public T Id { get; set; }
}
public abstract class BaseEntity
{
    public int TenantId { get; set; }
    public DateTime CreationTime { get; set; }
    public Guid CreatedBy { get; set; }
    public DateTime? ModifiedTime { get; set; }
    public Guid? ModifieddBy { get; set; }
    public bool Deleted { get; set; }
    public Guid? DeletedBy { get; set; }
    public DateTime? DeletedTime { get; set; }
}