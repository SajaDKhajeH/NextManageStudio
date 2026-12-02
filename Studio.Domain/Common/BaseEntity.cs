namespace Studio.Domain.Common;

public abstract class BaseEntity : BaseTenantEntity
{
    public DateTime? ModifiedTime { get; set; }
    public long? ModifiedById { get; set; }
    public bool Deleted { get; set; }
    public long? DeletedById { get; set; }
    public DateTime? DeletedTime { get; set; }
}