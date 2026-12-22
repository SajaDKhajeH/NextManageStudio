namespace Studio.Domain.Entities;

/// <summary>
/// One SMS the booking website owes someone (the customer or a staff number), written in the same transaction as the event that
/// caused it and sent later by a background job, so a failing SMS gateway can never fail a booking. The text is fixed at staging time.
/// </summary>
public class SiteSmsOutbox : ITenantOwned
{
    public const int MaxAttempts = 5;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long BookingRequestId { get; set; }
    /// <summary>Which message (<c>SiteSmsKinds</c>); with the request and the mobile it makes the row unique, so staging twice sends once.</summary>
    public string Kind { get; set; }
    public string Mobile { get; set; }
    public string Text { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime? SentUtc { get; set; }
    public int Attempts { get; set; }
    /// <summary>When the last send was tried; the next try waits longer after each failure.</summary>
    public DateTime? LastAttemptUtc { get; set; }
    /// <summary>Internal reason of the last failure; never shown to customers.</summary>
    public string LastError { get; set; }
    /// <summary>Given up (too many failures) or no longer wanted.</summary>
    public bool Canceled { get; set; }
}
