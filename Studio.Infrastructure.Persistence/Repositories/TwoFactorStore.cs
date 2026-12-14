using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="ITwoFactorStore"/>
/// <remarks>Every query goes through the tenant filters of the context (<c>UseTenant</c> included).</remarks>
public sealed class TwoFactorStore(StudioDbContext db) : ITwoFactorStore
{
    public Task<UserTwoFactor> FindAsync(long userId, CancellationToken ct)
        => db.Set<UserTwoFactor>().FirstOrDefaultAsync(x => x.UserId == userId, ct);

    public void Add(UserTwoFactor twoFactor) => db.Set<UserTwoFactor>().Add(twoFactor);

    public Task<bool> HoldsActiveRoleAsync(long userId, byte roleId, CancellationToken ct)
        => db.Set<UserRole>().AsNoTracking().AnyAsync(x => x.UserId == userId && x.Active && x.RoleId == roleId, ct);

    public async Task<bool> TryUseTimeStepAsync(long id, long timeStep, CancellationToken ct)
        => await db.Set<UserTwoFactor>()
            .Where(x => x.Id == id && (x.LastUsedTimeStep == null || x.LastUsedTimeStep < timeStep))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LastUsedTimeStep, timeStep), ct) == 1;

    public async Task<bool> TryUseRecoveryCodeAsync(long userId, string codeHash, DateTime utcNow, CancellationToken ct)
        => await db.Set<UserRecoveryCode>()
            .Where(x => x.UserId == userId && x.CodeHash == codeHash && x.UsedUtc == null)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.UsedUtc, utcNow), ct) == 1;

    public Task<int> CountRecoveryCodesAsync(long userId, CancellationToken ct)
        => db.Set<UserRecoveryCode>().CountAsync(x => x.UserId == userId && x.UsedUtc == null, ct);

    public async Task StageReplaceRecoveryCodesAsync(long userId, IReadOnlyCollection<string> codeHashes, CancellationToken ct)
    {
        var codes = db.Set<UserRecoveryCode>();
        codes.RemoveRange(await codes.Where(x => x.UserId == userId).ToListAsync(ct));
        codes.AddRange(codeHashes.Select(hash => new UserRecoveryCode { UserId = userId, CodeHash = hash }));
    }

    public Task<bool> IsTrustedDeviceAsync(long userId, string tokenHash, string passwordStamp, DateTime utcNow,
        CancellationToken ct)
        => db.Set<TrustedDevice>().AsNoTracking().AnyAsync(x => x.UserId == userId && x.TokenHash == tokenHash
                                                                && x.PasswordStamp == passwordStamp && x.ExpiresUtc > utcNow, ct);

    public void Add(TrustedDevice device) => db.Set<TrustedDevice>().Add(device);

    public async Task StageForgetDevicesAsync(long userId, CancellationToken ct)
    {
        var devices = db.Set<TrustedDevice>();
        devices.RemoveRange(await devices.Where(x => x.UserId == userId).ToListAsync(ct));
    }

    public async Task<bool> TryRegisterTicketAttemptAsync(long ticketId, int max, CancellationToken ct)
        => await db.Set<LoginTicket>()
            .Where(x => x.Id == ticketId && x.AwaitingSecondFactor && x.Attempts < max)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Attempts, x => x.Attempts + 1), ct) == 1;

    public async Task<bool> TryPassTicketAsync(long ticketId, CancellationToken ct)
        => await db.Set<LoginTicket>()
            .Where(x => x.Id == ticketId && x.AwaitingSecondFactor)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.AwaitingSecondFactor, false), ct) == 1;
}
