namespace Studio.Domain.Entities;

/// <summary>
/// The online booking website settings of one studio (one row per studio). The website address is not stored here: it is
/// <c>Tenant.WebsiteUrl</c>. Later phases add appearance, payment and SMS settings to this row.
/// </summary>
public class SiteProfile : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The studio switched its website on. Needs the platform feature too (<c>TenantFeature</c>).</summary>
    public bool Enabled { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
