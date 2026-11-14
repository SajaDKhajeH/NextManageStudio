namespace Studio.Domain.Entities;

/// <summary>
/// Entity for storing Captcha authentication keys
/// </summary>
public class AuthKey : ITenantOwned // DOM-01: written by anonymous requests, so no CreatedById
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public DateTime CreationTime { get; set; }
    /// <summary>
    /// The captcha code/key that user needs to enter
    /// </summary>
    public string Key { get; set; }

    /// <summary>
    /// Whether this captcha has been successfully authenticated
    /// </summary>
    public bool Authenticated { get; set; }
    public DateTime? AuthenticatedTime { get; set; }

    /// <summary>
    /// Expiration time for this captcha (typically 5-10 minutes from creation)
    /// </summary>
    public DateTime ExpirationTime { get; set; }

    /// <summary>
    /// IP address of the requester (for security tracking)
    /// </summary>
    public string IpAddress { get; set; }
}
