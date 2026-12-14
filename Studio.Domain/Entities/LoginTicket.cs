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
}
