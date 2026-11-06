namespace Studio.Shared.Tenancy;

public class TenantContext
{
    public int TenantId { get; set; }
    public string TenantName { get; set; } = string.Empty;
    public string? EnamadId { get; set; }
    public string? EnamadCode { get; set; }
    /// <summary>
    /// Absolute origin the tenant is served from, e.g. <c>https://panel.example.ir</c> or <c>http://localhost:57706</c>
    /// (built by <see cref="TenantOrigin.Normalize"/>; empty when the tenant has no usable domain).
    /// </summary>
    public string Domain { get; set; } = string.Empty;

    public bool IsDemo
    {
        get
        {
            if (string.IsNullOrEmpty(Domain))
                return false;
            if (Domain.Contains("localhost"))
                return true;
            if (Domain.Contains("stage.studiomanagement.ir"))
                return true;

            return false;
        }
    }
}
