namespace Studio.Domain.Entities;

/// <summary>Tenant setting (key/value). Tenant-owned (DOM-01).</summary>
public class Setting : ITenantOwned
{
    public int Id { get; set; }
    public int TenantId { get; set; }
    public string Key { get; set; }
    public string Value { get; set; }
}
