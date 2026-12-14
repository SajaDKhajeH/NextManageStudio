namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;

/// <summary>One sign-in attempt or security event. Enum values are returned by name (stable wire values).</summary>
public sealed class LoginAuditLogDto
{
    public long Id { get; set; }
    /// <summary>When it happened, UTC.</summary>
    public DateTime OccurredAtUtc { get; set; }
    /// <summary>Password | Otp</summary>
    public string Method { get; set; }
    /// <summary>Succeeded | RoleSelectionRequired | UnknownUser | WrongPassword | AccountInactive | NoActiveRole | InvalidRole | InvalidOtp</summary>
    public string Outcome { get; set; }
    public bool IsSuccess { get; set; }
    public long? UserId { get; set; }
    /// <summary>Current display name of the user / customer; null for unknown users or deleted people.</summary>
    public string FullName { get; set; }
    /// <summary>User name (staff) or mobile number (customer) the caller typed.</summary>
    public string AttemptedIdentifier { get; set; }
    /// <summary>Role name, or null (customers, and attempts that never reached a role).</summary>
    public string Role { get; set; }
    public string IpAddress { get; set; }
    public string UserAgent { get; set; }
    /// <summary>Name of the <c>SecurityEvents</c> value; null for a sign-in attempt.</summary>
    public string EventType { get; set; }
    /// <summary>Who did it, for an event one staff member did to another.</summary>
    public string ActorName { get; set; }
}
