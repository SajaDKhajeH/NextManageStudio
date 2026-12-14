using Studio.Domain.Entities;

namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Second factors, backup codes and trusted devices of the current tenant. <c>Add</c> and <c>Stage*</c> commit in the
/// caller's <c>SaveChangesAsync</c>; the <c>Try*</c> writes are single statements that apply at once and succeed for
/// exactly one caller.
/// </summary>
public interface ITwoFactorStore
{
    /// <summary>Tracked.</summary>
    Task<UserTwoFactor> FindAsync(long userId, CancellationToken ct);

    void Add(UserTwoFactor twoFactor);

    Task<bool> HoldsActiveRoleAsync(long userId, byte roleId, CancellationToken ct);

    /// <summary>False when this step or a later one was already used (replay).</summary>
    Task<bool> TryUseTimeStepAsync(long id, long timeStep, CancellationToken ct);

    Task<bool> TryUseRecoveryCodeAsync(long userId, string codeHash, DateTime utcNow, CancellationToken ct);
    Task<int> CountRecoveryCodesAsync(long userId, CancellationToken ct);

    /// <summary>Removes the user's codes and adds these (none to just remove).</summary>
    Task StageReplaceRecoveryCodesAsync(long userId, IReadOnlyCollection<string> codeHashes, CancellationToken ct);

    Task<bool> IsTrustedDeviceAsync(long userId, string tokenHash, string passwordStamp, DateTime utcNow,
        CancellationToken ct);

    void Add(TrustedDevice device);
    Task StageForgetDevicesAsync(long userId, CancellationToken ct);

    /// <summary>Counts one code against the ticket; false once <paramref name="max"/> were counted.</summary>
    Task<bool> TryRegisterTicketAttemptAsync(long ticketId, int max, CancellationToken ct);

    /// <summary>Clears <see cref="LoginTicket.AwaitingSecondFactor"/>.</summary>
    Task<bool> TryPassTicketAsync(long ticketId, CancellationToken ct);
}
