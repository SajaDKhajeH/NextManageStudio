namespace Studio.Domain.Entities;

/// <summary>A single-use backup code of the second factor. Only the hash is stored.</summary>
public class UserRecoveryCode : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long UserId { get; set; }
    public string CodeHash { get; set; }
    public DateTime? UsedUtc { get; set; }
}
