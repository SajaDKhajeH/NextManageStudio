namespace Studio.Application.Features.Tenants.Queries.GetTenants;

public class TenantDto
{
    public int Id { get; set; }
    public string FullName { get; set; }
    public string Mobile { get; set; }
    public string WebsiteUrl { get; set; }
    public string BookingUrl { get; set; }
    /// <summary>Jalali <c>yyyy/MM/dd</c>, or <c>null</c>.</summary>
    public string BirthDate { get; set; }
    public string DomainName { get; set; }
    public string BusinessName { get; set; }
    public string Address { get; set; }
    public string Tel { get; set; }
    public bool IsActive { get; set; }
}