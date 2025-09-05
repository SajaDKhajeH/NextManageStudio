namespace Studio.Domain.Entities;

public class ViewFamily
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public DateTime CreationTime { get; set; }
    public long CreatedById { get; set; }
    public long? DiscoveryMethodId { get; set; }
    public string FatherFullName { get; set; }
    public string MotherFullName { get; set; }
    public string FatherMobile { get; set; }
    public string MotherMobile { get; set; }
    public string CreatorFullName { get; set; }
}
