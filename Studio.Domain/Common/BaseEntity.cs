namespace Studio.Domain.Common;

public abstract class BaseEntity
{
    public Guid Id { get; set; }
    public int TenantId { get; set; }
    public bool Deleted { get; set; }
    public long? DeletedBy { get; set; }
    public DateTime? DeletedTime { get; set; }
}