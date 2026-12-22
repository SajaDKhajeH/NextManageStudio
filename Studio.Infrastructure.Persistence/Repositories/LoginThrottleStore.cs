using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Domain.Entities;
using System.Data;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <inheritdoc cref="ILoginThrottleStore"/>
/// <remarks>
/// The count and the limits are decided by one UPDATE, so concurrent attempts are serialized on the row. Every
/// statement carries an explicit <c>TenantId</c>.
/// </remarks>
public sealed class LoginThrottleStore(StudioDbContext db) : ILoginThrottleStore
{
    // Base: what was counted before this attempt. Old attempts are forgotten; after a block the captcha stays required.
    private const string RegisterSql = """
        SET NOCOUNT ON;
        INSERT INTO base.LoginThrottle (TenantId, UserNameKey, AttemptCount, LastAttemptUtc)
        SELECT @tenant, @key, 0, @now
        WHERE NOT EXISTS (SELECT 1 FROM base.LoginThrottle WITH (UPDLOCK, HOLDLOCK)
                          WHERE TenantId = @tenant AND UserNameKey = @key);

        UPDATE t SET
            AttemptCount = c.Base + 1,
            LastAttemptUtc = @now,
            BlockedUntilUtc = CASE WHEN c.Base + 1 >= @blockAfter THEN @blockedUntil ELSE NULL END
        OUTPUT inserted.AttemptCount AS [Value]
        FROM base.LoginThrottle AS t
        CROSS APPLY (SELECT CASE
                WHEN t.LastAttemptUtc < @forgetBefore THEN 0
                WHEN t.BlockedUntilUtc <= @now THEN @captchaAfter
                ELSE t.AttemptCount END AS Base) AS c
        WHERE t.TenantId = @tenant AND t.UserNameKey = @key
          AND (t.BlockedUntilUtc IS NULL OR t.BlockedUntilUtc <= @now)
          AND (c.Base < @captchaAfter OR @captchaPassed = 1);
        """;

    public async Task<LoginAttempt> RegisterAttemptAsync(int tenantId, string userNameKey, bool captchaPassed,
        LoginThrottleOptions limits, DateTime utcNow, CancellationToken ct)
    {
        var counted = await db.Database.SqlQueryRaw<int>(RegisterSql,
                Int("@tenant", tenantId),
                new SqlParameter("@key", SqlDbType.NVarChar, LoginThrottle.UserNameKeyMaxLength) { Value = userNameKey },
                Time("@now", utcNow),
                Time("@blockedUntil", utcNow.AddMinutes(limits.BlockMinutes)),
                Time("@forgetBefore", utcNow.AddHours(-limits.ForgetAfterHours)),
                Int("@captchaAfter", limits.CaptchaAfter),
                Int("@blockAfter", limits.BlockAfter),
                new SqlParameter("@captchaPassed", SqlDbType.Bit) { Value = captchaPassed })
            .ToListAsync(ct);

        if (counted.Count == 1)
            return new LoginAttempt(LoginAttemptStatus.Granted, counted[0]);

        var blocked = await Rows(tenantId, userNameKey).AnyAsync(x => x.BlockedUntilUtc > utcNow, ct);
        return new LoginAttempt(blocked ? LoginAttemptStatus.Blocked : LoginAttemptStatus.CaptchaRequired);
    }

    public Task ResetAsync(int tenantId, string userNameKey, CancellationToken ct)
        => Rows(tenantId, userNameKey).ExecuteDeleteAsync(ct);

    private IQueryable<LoginThrottle> Rows(int tenantId, string userNameKey)
        => db.Set<LoginThrottle>().IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.UserNameKey == userNameKey);

    private static SqlParameter Int(string name, int value) => new(name, SqlDbType.Int) { Value = value };

    private static SqlParameter Time(string name, DateTime value) => new(name, SqlDbType.DateTime2) { Value = value };
}
