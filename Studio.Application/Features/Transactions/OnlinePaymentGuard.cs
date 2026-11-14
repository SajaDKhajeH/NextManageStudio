using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Transactions;

/// <summary>
/// One open gateway session per family (APP-306). Payment initiation was check-then-act: two tabs or a double click
/// opened two sessions for the same debt, both could be paid and both were credited. Begin now runs under a per-family
/// application lock and refuses while a recently begun, not yet verified session exists.
/// </summary>
internal static class OnlinePaymentGuard
{
    /// <summary>
    /// How long a begun session blocks a new one. Short on purpose: a customer who closed the gateway page can retry
    /// soon; the verify-time overpayment check covers what is left.
    /// </summary>
    public static readonly TimeSpan OpenSessionWindow = TimeSpan.FromMinutes(3);

    public const string InProgressMessage =
        "یک پرداخت برای این حساب در حال انجام است. اگر صفحه درگاه را بسته‌اید، چند دقیقه دیگر دوباره تلاش کنید.";

    public static Task LockAsync(IStudioUnitOfWork uow, int tenantId, long familyId, CancellationToken ct)
        => uow.AcquireExclusiveLockAsync($"online-payment-family:{tenantId}:{familyId}", ct);

    /// <summary>A session of the family that reached the gateway (has an authority) and is not verified yet.</summary>
    public static Task<bool> HasOpenSessionAsync(IStudioUnitOfWork uow, long familyId, CancellationToken ct)
    {
        var since = DateTime.Now - OpenSessionWindow; // CreationTime is stamped with local time
        return uow.OnlinePayments.AnyAsync(x =>
            x.FamilyId == familyId &&
            x.Authority != null &&
            x.VerifiedTime == null &&
            x.CreationTime >= since, ct);
    }
}
