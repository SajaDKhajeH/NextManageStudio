namespace Studio.Domain.Entities;

/// <summary>
/// The second factor of one staff user (AUTH 2). Secrets are stored encrypted. The row can exist without a secret: it
/// then only remembers when an Admin's grace period started.
/// </summary>
public class UserTwoFactor : ITenantOwned
{
    public const int SecretMaxLength = 1000;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long UserId { get; set; }

    /// <summary>Encrypted secret in use; null while two-factor is off for this user.</summary>
    public string Secret { get; set; }

    /// <summary>Encrypted secret of a setup that is not confirmed yet.</summary>
    public string PendingSecret { get; set; }

    public DateTime? EnabledUtc { get; set; }

    /// <summary>The TOTP time step accepted last; a code of that step or an older one is refused (replay).</summary>
    public long? LastUsedTimeStep { get; set; }

    public DateTime? GraceStartedUtc { get; set; }
}
