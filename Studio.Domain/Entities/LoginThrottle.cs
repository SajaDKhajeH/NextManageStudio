namespace Studio.Domain.Entities;

/// <summary>
/// Password attempts for one typed user name of a tenant since the last success, whether or not such a user exists
/// (a counter on <c>User</c> would reveal which names are real). A successful sign-in deletes the row.
/// Written only through <c>ILoginThrottleStore</c>.
/// </summary>
public class LoginThrottle : ITenantOwned // written by anonymous requests, so no CreatedById
{
    public const int UserNameKeyMaxLength = 100;

    public long Id { get; set; }
    public int TenantId { get; set; }

    /// <summary>The normalized user name (<c>LoginThrottleKey.For</c>).</summary>
    public string UserNameKey { get; set; }

    public int AttemptCount { get; set; }
    public DateTime LastAttemptUtc { get; set; }
    public DateTime? BlockedUntilUtc { get; set; }
}
