namespace Studio.Domain.Entities;

/// <summary>
/// A request the studio's website handed over (<c>POST api/site/leads</c>): which follow-up case it became. The website sends
/// again after a lost answer, so the row is what makes one request one case, also after staff deleted that case. No
/// personal data here: name, mobile and message are on the family and the case.
/// </summary>
public class SiteLead : ITenantOwned
{
    public const int ReferenceCodeMaxLength = 32;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The website's own id of the request; unique within the studio.</summary>
    public Guid LeadId { get; set; }
    /// <summary>The tracking code the website gave the customer.</summary>
    public string ReferenceCode { get; set; }
    public long FamilyId { get; set; }
    public long TrackId { get; set; }
    public DateTime CreatedUtc { get; set; }
}
