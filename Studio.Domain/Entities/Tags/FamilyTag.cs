namespace Studio.Domain.Entities.Tags;

public class FamilyTag : BaseTenantEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long TagId { get; set; }
    public Tag Tag { get; set; }
}
