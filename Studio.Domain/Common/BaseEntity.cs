namespace Studio.Domain.Common;

public abstract class BaseEntity<T> : BaseEntity where T : struct
{
    public T Id { get; set; }
}
public abstract class BaseEntity
{
    public int TenantId { get; set; }
    public DateTime CreationTime { get; set; }
    public long CreatedById { get; set; }
    public DateTime? ModifiedTime { get; set; }
    public long? ModifiedById { get; set; }
    public bool Deleted { get; set; }
    public long? DeletedById { get; set; }
    public DateTime? DeletedTime { get; set; }
}