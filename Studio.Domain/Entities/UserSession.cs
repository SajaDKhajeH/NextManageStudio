namespace Studio.Domain.Entities;

/// <summary>
/// One staff sign-in on one browser (AUTH 1). Access tokens name it by <see cref="Sid"/>; revoking the row ends them.
/// The refresh token is <c>key.secret</c>: the key stays for the life of the session, the secret changes on every use.
/// Only hashes of both are stored.
/// </summary>
public class UserSession : ITenantOwned // created by anonymous requests, so no CreatedById
{
    public const int HashLength = 64;
    public const int IpMaxLength = 64;
    public const int UserAgentMaxLength = 512;
    public const int RevokeReasonMaxLength = 32;
    public const int ImpersonatorMaxLength = 100;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public Guid Sid { get; set; }
    public long UserId { get; set; }
    public long UserRoleId { get; set; }

    public string RefreshKeyHash { get; set; }
    public string RefreshTokenHash { get; set; }
    public string PreviousTokenHash { get; set; }

    public DateTime CreatedUtc { get; set; }

    /// <summary>Sign-in or the last refresh.</summary>
    public DateTime LastSeenUtc { get; set; }

    public DateTime IdleExpiresUtc { get; set; }
    public DateTime AbsoluteExpiresUtc { get; set; }
    public string Ip { get; set; }
    public string UserAgent { get; set; }
    public DateTime? RevokedUtc { get; set; }
    public string RevokeReason { get; set; }

    /// <summary>The platform admin behind a support session; null for the user's own sign-in.</summary>
    public string ImpersonatorUserName { get; set; }
}
