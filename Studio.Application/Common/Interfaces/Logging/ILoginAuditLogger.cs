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

public interface ILoginAuditLogger
{
    /// <summary>
    /// Records one sign-in attempt. Never throws (other than for cancellation): auditing must not break signing in.
    /// </summary>
    Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default);
}
