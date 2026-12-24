namespace Studio.Domain.Entities;

public class Tenant
{
    public int Id { get; set; }
    public string ApiKey { get; set; }
    public string FullName { get; set; }
    public string Mobile { get; set; }
    public string Tel { get; set; }
    public string PostalCode { get; set; }
    public string State { get; set; }
    public string City { get; set; }
    public string WebsiteUrl { get; set; }
    public string DomainName { get; set; }
    public string BusinessName { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? LastExportDate { get; set; }
    public bool Active { get; set; }
    public string Address { get; set; }
    /// <summary>Instagram page shown on the booking website: a handle, <c>@handle</c> or a profile link. Optional.</summary>
    public string Instagram { get; set; }
}