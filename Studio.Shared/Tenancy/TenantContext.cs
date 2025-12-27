namespace Studio.Shared.Tenancy;

public class TenantContext
{
    public int TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string? EnamadId { get; set; }
    public string? EnamadCode { get; set; }
    /// <summary>
    /// https://localhost:57706
    /// </summary>
    public string Domain { get; set; } = string.Empty;
}
