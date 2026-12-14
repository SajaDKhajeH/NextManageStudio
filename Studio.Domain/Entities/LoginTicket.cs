namespace Studio.Domain.Entities;

/// <summary>
/// Proof that the password was accepted, for the one step that still follows (role choice). Single use: redeeming
/// deletes the row. Only the hash of the ticket is stored.
/// </summary>
public class LoginTicket : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public string TokenHash { get; set; }
    public long UserId { get; set; }
    public bool RememberMe { get; set; }
    public DateTime ExpiresUtc { get; set; }

    /// <summary>The password was right but the second factor is still owed: the ticket cannot choose a role yet.</summary>
    public bool AwaitingSecondFactor { get; set; }

    /// <summary>Codes tried with this ticket.</summary>
    public int Attempts { get; set; }
}
