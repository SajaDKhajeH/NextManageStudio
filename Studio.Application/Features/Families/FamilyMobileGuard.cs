using Studio.Application.Common.Interfaces;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families;

/// <summary>
/// "A mobile belongs to one family" (APP-205). Persons are kept when their family is deleted, so the rule is about
/// (non-deleted) families and cannot be a unique index on Person; instead every check-then-write on a mobile runs under
/// an application lock per tenant and mobile, inside the caller's transaction.
/// </summary>
internal static class FamilyMobileGuard
{
    /// <summary>Canonical form, or the input unchanged when it is empty/invalid (validators reject invalid ones).</summary>
    public static string Normalize(string mobile)
        => string.IsNullOrWhiteSpace(mobile) ? null : mobile.NormalizeMobile() ?? mobile;

    /// <summary>Locks the given mobiles (ordinal order → no lock-order deadlocks). Requires an active transaction.</summary>
    public static async Task LockAsync(IStudioUnitOfWork uow, ICurrentTenantService tenant, CancellationToken ct, params string[] mobiles)
    {
        foreach (var mobile in mobiles.Where(m => !string.IsNullOrEmpty(m)).Distinct().Order(StringComparer.Ordinal))
            await uow.AcquireExclusiveLockAsync($"family-mobile:{tenant.CurrentTenant.TenantId}:{mobile}", ct);
    }

    /// <summary>Does another (non-deleted) family use <paramref name="mobile"/> for the father or the mother?</summary>
    public static Task<bool> IsUsedByAnotherFamilyAsync(IStudioUnitOfWork uow, string mobile, long? exceptFamilyId, CancellationToken ct)
        => uow.Families
            .Where(f => exceptFamilyId == null || f.Id != exceptFamilyId)
            .AnyAsync(f => f.Father.Mobile == mobile || f.Mother.Mobile == mobile, ct);
}
