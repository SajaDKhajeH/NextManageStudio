namespace Studio.Domain.Common;

public abstract class BaseTenantEntity : CreateableEntity
{
    public int TenantId { get; set; }

}