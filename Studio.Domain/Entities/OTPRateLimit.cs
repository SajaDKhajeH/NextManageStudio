namespace Studio.Domain.Entities;

/// <summary>
/// Entity for tracking OTP request attempts and enforcing rate limits
/// </summary>
public class OTPRateLimit : ITenantOwned // DOM-01: written by anonymous requests, so no CreatedById
{
    /// <summary>
    /// Mobile number requesting OTP
    /// </summary>
    public string MobileNumber { get; set; }

    /// <summary>
    /// Number of OTP requests made in current session
    /// </summary>
    public int AttemptCount { get; set; }

    /// <summary>
    /// Time when the user can request next OTP
    /// </summary>
    public DateTime NextAllowedRequestTime { get; set; }

    /// <summary>
    /// Time when the user is blocked until (for 2-hour block after 4th attempt)
    /// </summary>
    public DateTime? BlockedUntil { get; set; }

    /// <summary>
    /// IP address of the requester (for security tracking)
    /// </summary>
    public string IpAddress { get; set; }

    /// <summary>
    /// Last OTP request time
    /// </summary>
    public DateTime LastRequestTime { get; set; }

    /// <summary>
    /// Session start time (resets after successful login or after block expires)
    /// </summary>
    public DateTime SessionStartTime { get; set; }
    public long Id { get; set; }
    public int TenantId { get; set; }
    public DateTime CreationTime { get; set; }
    public DateTime? ModifiedTime { get; set; }
}
