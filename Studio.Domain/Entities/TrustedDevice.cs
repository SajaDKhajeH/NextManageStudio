namespace Studio.Domain.Entities;

/// <summary>A browser that may skip the second factor until <see cref="ExpiresUtc"/>. Only hashes are stored.</summary>
public class TrustedDevice : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long UserId { get; set; }
    public string TokenHash { get; set; }

    /// <summary>Hash of the stored password hash at the time: any password change ends the trust.</summary>
    public string PasswordStamp { get; set; }

    public DateTime CreatedUtc { get; set; }
    public DateTime ExpiresUtc { get; set; }
}
