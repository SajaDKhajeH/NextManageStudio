namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Atomic state changes for customer OTP codes (SEC-A02). Both operations are single conditional UPDATEs, so
/// concurrent requests cannot exceed the attempt limit or redeem the same code twice (no check-then-act).
/// </summary>
public interface IOtpChallengeStore
{
    /// <summary>
    /// Counts one verification attempt for the OTP notification. Returns <c>false</c> (and counts nothing) when the
    /// code was already used/cancelled or <paramref name="maxAttempts"/> attempts were already made — the caller must
    /// then reject the request without comparing the code.
    /// </summary>
    Task<bool> TryRegisterAttemptAsync(int tenantId, long notificationId, int maxAttempts, CancellationToken ct);

    /// <summary>
    /// Marks the OTP as used. Returns <c>false</c> when another request already consumed or cancelled it.
    /// </summary>
    Task<bool> TryConsumeAsync(int tenantId, long notificationId, long consumedById, DateTime consumedAt, CancellationToken ct);
}
