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
    /// <summary>The studio's own website. Shown only; nothing finds a studio by it. Its booking website is <see cref="BookingUrl"/>.</summary>
    public string WebsiteUrl { get; set; }
    /// <summary>
    /// The studio's booking website. It identifies the studio on the booking API (<c>Origin</c>) and customers return to it from the
    /// gateway. Empty, <c>-</c> or <c>null</c>: none.
    /// </summary>
    public string BookingUrl { get; set; }
    public string DomainName { get; set; }
    public string BusinessName { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? LastExportDate { get; set; }
    public bool Active { get; set; }
    public string Address { get; set; }
    /// <summary>Instagram page shown on the booking website: a handle, <c>@handle</c> or a profile link. Optional.</summary>
    public string Instagram { get; set; }
    /// <summary>Birth date of the owner (<see cref="FullName"/>). Private: only the platform admin panel reads it. Optional.</summary>
    public DateOnly? BirthDate { get; set; }
}