namespace Studio.Domain.Entities;

/// <summary>
/// One support sign-in of a platform admin as a studio's staff member: the single-use code that carries it to the
/// studio's own domain, and the durable record of who did it, why and when. Never deleted, never shown to the studio.
/// </summary>
public class ImpersonationGrant : ITenantOwned // the platform admin has no user row, so no CreatedById
{
    public const int UserNameMaxLength = 100;
    public const int ReasonMaxLength = 300;

    public long Id { get; set; }
    public int TenantId { get; set; }

    /// <summary>Hash of the code; the code itself is returned once and never stored.</summary>
    public string CodeHash { get; set; }

    public long UserId { get; set; }
    public long UserRoleId { get; set; }
    public string PlatformUserName { get; set; }
    public string Reason { get; set; }

    /// <summary>False: the session may only read.</summary>
    public bool AllowWrite { get; set; }

    public string Ip { get; set; }
    public DateTime CreatedUtc { get; set; }
    public DateTime CodeExpiresUtc { get; set; }

    /// <summary>When the code was exchanged; a code works once.</summary>
    public DateTime? ConsumedUtc { get; set; }

    /// <summary>The session the code turned into.</summary>
    public Guid? Sid { get; set; }

    /// <summary>Set when the support person ends it; otherwise the session simply expires.</summary>
    public DateTime? EndedUtc { get; set; }
}
