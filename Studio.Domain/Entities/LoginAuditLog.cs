namespace Studio.Domain.Entities;

/// <summary>
/// Append-only record of one sign-in attempt (successful or not) or account security event, for security and usage reports.
/// <para>
/// It deliberately has no <c>CreatedById</c> / foreign keys: failed attempts by unknown or anonymous callers have no
/// user, and an audit row must outlive (and never block the deletion of) the person it refers to.
/// Passwords, one-time codes and tokens are never stored.
/// </para>
/// </summary>
public class LoginAuditLog : ITenantOwned
{
    /// <summary>Column sizes; the writer truncates caller-controlled text to these so a long header can never fail the insert.</summary>
    public const int IdentifierMaxLength = 100;
    public const int IpAddressMaxLength = 45;
    public const int UserAgentMaxLength = 512;

    public long Id { get; set; }
    public int TenantId { get; set; }

    /// <summary>When the attempt happened (UTC).</summary>
    public DateTime OccurredAtUtc { get; set; }

    public LoginMethods Method { get; set; }
    public LoginOutcomes Outcome { get; set; }

    /// <summary>
    /// <c>null</c> for a sign-in attempt. A security event has <see cref="LoginOutcomes.SecurityEvent"/> as outcome, and
    /// <see cref="UserId"/> is the account it happened to.
    /// </summary>
    public SecurityEvents? EventType { get; set; }

    /// <summary>Who did it, when that is a staff member other than <see cref="UserId"/>.</summary>
    public long? ActorUserId { get; set; }

    /// <summary>
    /// Person id of the user (staff) or customer, when the attempt could be tied to one; <c>null</c> for unknown users.
    /// Not a foreign key (see class remarks).
    /// </summary>
    public long? UserId { get; set; }

    /// <summary>User name (staff) or normalized mobile number (customer) exactly as the caller supplied it.</summary>
    public string AttemptedIdentifier { get; set; }

    /// <summary>Role the sign-in was for: the issued token's role, else the role the caller asked for. <c>null</c> when none.</summary>
    public Roles? Role { get; set; }

    public string IpAddress { get; set; }
    public string UserAgent { get; set; }
}
