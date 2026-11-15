namespace Studio.Application.Features.Authentication;

/// <summary>
/// Resolves the staff user that owns a mobile number in the current tenant, for password recovery — one rule shared by
/// <c>SendResetPasswordOTP</c> and <c>ResetPasswordByOTP</c>, so both always mean the same user. Only an <b>active</b>
/// user matches, and only when exactly one active user has the number: an ambiguous number (legacy duplicates) never
/// resets anyone's password.
/// </summary>
public static class StaffByMobile
{
    public sealed record Staff(long UserId, int TenantId, string UserName);

    /// <param name="mobile">Already normalized with <c>NormalizeMobile()</c>.</param>
    public static async Task<Staff> FindAsync(IStudioUnitOfWork uow, string mobile, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(mobile))
            return null;

        // Tenant + soft-delete filters apply (Person query filter).
        var matches = await uow.Users
            .AsNoTracking()
            .Where(x => x.Active && x.Mobile == mobile)
            .OrderBy(x => x.Id)
            .Select(x => new Staff(x.Id, x.TenantId, x.UserName))
            .Take(2)
            .ToListAsync(ct);

        return matches.Count == 1 ? matches[0] : null;
    }
}
