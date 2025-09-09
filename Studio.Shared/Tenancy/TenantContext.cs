namespace Studio.Shared.Tenancy;

public class TenantContext
{
    public int TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    /// <summary>
    /// https://localhost:57706
    /// </summary>
    public string Domain { get; set; } = string.Empty;
}
