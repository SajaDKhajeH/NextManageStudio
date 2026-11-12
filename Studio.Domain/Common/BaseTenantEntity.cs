namespace Studio.Domain.Common;

public abstract class BaseTenantEntity : CreateableEntity, ITenantOwned
{
    public int TenantId { get; set; }

}