using Studio.Domain.Enums;

namespace Studio.Application.Common.Interfaces.Logging;

/// <summary>What the sign-in handlers know about one attempt. The logger adds the time, tenant, IP address and user agent.</summary>
/// <param name="Method">How the caller tried to sign in.</param>
/// <param name="Outcome">What became of the attempt.</param>
/// <param name="AttemptedIdentifier">User name or mobile number as supplied by the caller. Never a password or code.</param>
/// <param name="UserId">Person id when the attempt could be tied to a user / customer.</param>
/// <param name="Role">Role the sign-in was for (issued, else requested), when known.</param>
public sealed record LoginAuditEntry(
    LoginMethods Method,
    LoginOutcomes Outcome,
    string AttemptedIdentifier,
    long? UserId = null,
    Roles? Role = null);

/// <param name="UserId">The account it happened to.</param>
/// <param name="ActorUserId">The staff member who did it to someone else; null for the owner's own action.</param>
/// <param name="TenantId">Only when it differs from the request's tenant (platform admin actions).</param>
/// <param name="Identifier">User name of the account; looked up from <paramref name="UserId"/> when null.</param>
public sealed record SecurityAuditEntry(
    SecurityEvents Event,
    long? UserId,
    long? ActorUserId = null,
    int? TenantId = null,
    string Identifier = null);

public interface ILoginAuditLogger
{
    /// <summary>
    /// Records an account security event, when <c>Authentication:SecurityAudit:Enabled</c> is on. Call it after the action
    /// is saved. Never throws and takes no cancellation token: the action has already happened.
    /// </summary>
    Task LogEventAsync(SecurityAuditEntry entry);

    /// <summary>
    /// Records one sign-in attempt. Never throws (other than for cancellation): auditing must not break signing in.
    /// </summary>
    Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default);
}
