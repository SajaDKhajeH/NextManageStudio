namespace Studio.Domain.Entities;

/// <summary>
/// One sign-in of a customer (a father or mother) on the customer panel. The access token names it by <see cref="Sid"/>;
/// signing out revokes the row and ends the token. Separate from <see cref="UserSession"/> on purpose: a customer is a
/// <see cref="Person"/>, and person ids and staff user ids may be equal.
/// </summary>
public class CustomerSession : ITenantOwned // created by anonymous requests, so no CreatedById
{
    public const int MobileMaxLength = 11;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public Guid Sid { get; set; }
    public long PersonId { get; set; }
    /// <summary>The number that received the code. The session ends when the studio changes the person's mobile.</summary>
    public string Mobile { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
    public DateTime? RevokedUtc { get; set; }
}
