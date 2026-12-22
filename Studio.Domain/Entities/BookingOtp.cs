namespace Studio.Domain.Entities;

/// <summary>
/// A verification code sent by the booking website to a mobile (any mobile, customer or not, so the site cannot tell them
/// apart). Only a keyed hash of the code is kept. It also serves as the studio's daily SMS count.
/// </summary>
public class BookingOtp : ITenantOwned
{
    public const int MaxVerifyAttempts = 5;
    public const int LifetimeSeconds = 120;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>Canonical mobile.</summary>
    public string Mobile { get; set; }
    public byte[] CodeHash { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public int Attempts { get; set; }
    /// <summary>Set when the code was used, or when it was cancelled because the SMS could not be sent.</summary>
    public DateTime? ConsumedUtc { get; set; }
}
