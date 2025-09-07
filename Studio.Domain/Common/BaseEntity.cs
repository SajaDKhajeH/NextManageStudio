namespace Studio.Domain.Common;

public abstract class BaseEntity: CreateableEntity
{
    public int TenantId { get; set; }
    public DateTime? ModifiedTime { get; set; }
    public long? ModifiedById { get; set; }
    public bool Deleted { get; set; }
    public long? DeletedById { get; set; }
    public DateTime? DeletedTime { get; set; }
}