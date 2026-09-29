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
    public string Protocol => "http://";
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
