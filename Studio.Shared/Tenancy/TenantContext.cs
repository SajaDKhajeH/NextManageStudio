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

    // SEC-D04: the former IsDemo (substring match on Domain that returned OTPs in API responses) was removed;
    // see OtpDeliveryOptions.ReturnCodeInResponse (Development only).
}
