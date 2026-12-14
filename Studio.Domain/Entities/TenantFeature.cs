namespace Studio.Domain.Entities;

/// <summary>
/// Whether the platform made one optional module available to one tenant. No row = not available. Written only by a
/// platform admin; the studio's own switches (Settings.aspx) work on top of it.
/// </summary>
public class TenantFeature : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>One of <c>TenantFeatureKeys</c>.</summary>
    public string Key { get; set; }
    public bool Enabled { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}
