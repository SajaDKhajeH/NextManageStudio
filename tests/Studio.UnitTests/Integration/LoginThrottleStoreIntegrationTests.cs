using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// AUTH 0-3: the password-attempt counter against a real SQL Server. Opt-in: runs only when
/// <c>STUDIO_INTEGRATION_DB</c> holds a connection string of a migrated database. Uses a random user name and removes it.
/// </summary>
public class LoginThrottleStoreIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int TenantId = 987_654; // the table has no foreign key
    private static readonly LoginThrottleOptions Limits = new() { CaptchaAfter = 5, BlockAfter = 10, BlockMinutes = 15 };
    private static readonly DateTime Now = new(2027, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    private static StudioDbContext NewContext() => new(
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
        TestStudioDbContext.NoUserService,
        TestStudioDbContext.NoTenantService);

    private static async Task<LoginAttempt> Try(string key, bool captcha, DateTime? at = null, int tenantId = TenantId)
    {
        await using var db = NewContext();
        return await new LoginThrottleStore(db).RegisterAttemptAsync(tenantId, key, captcha, Limits, at ?? Now, default);
    }

    private static async Task Reset(string key, int tenantId = TenantId)
    {
        await using var db = NewContext();
        await new LoginThrottleStore(db).ResetAsync(tenantId, key, default);
    }

    [Fact]
    public async Task Parallel_guesses_never_pass_the_captcha_or_block_limits()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var key = "IT-" + Guid.NewGuid().ToString("N");
        try
        {
            // 40 at once on a new name, none with a captcha: exactly five get through.
            var plain = await Task.WhenAll(Enumerable.Range(0, 40).Select(_ => Try(key, false)));
            Assert.Equal(5, plain.Count(x => x.Status == LoginAttemptStatus.Granted));
            Assert.Equal(35, plain.Count(x => x.Status == LoginAttemptStatus.CaptchaRequired));

            // With correct captchas: five more, then the name is paused.
            var solved = await Task.WhenAll(Enumerable.Range(0, 40).Select(_ => Try(key, true)));
            Assert.Equal(new[] { 6, 7, 8, 9, 10 },
                solved.Where(x => x.Status == LoginAttemptStatus.Granted).Select(x => x.Attempts).Order());
            Assert.Equal(35, solved.Count(x => x.Status == LoginAttemptStatus.Blocked));
            Assert.Equal(LoginAttemptStatus.Blocked, (await Try(key, true, Now.AddMinutes(14))).Status);

            // After the pause the captcha is still required.
            Assert.Equal(LoginAttemptStatus.CaptchaRequired, (await Try(key, false, Now.AddMinutes(16))).Status);
            Assert.Equal(new LoginAttempt(LoginAttemptStatus.Granted, 6), await Try(key, true, Now.AddMinutes(16)));

            // Old attempts are forgotten, and so is everything after a success.
            Assert.Equal(new LoginAttempt(LoginAttemptStatus.Granted, 1), await Try(key, false, Now.AddHours(48)));
            await Reset(key);
            Assert.Equal(new LoginAttempt(LoginAttemptStatus.Granted, 1), await Try(key, false));
        }
        finally
        {
            await Reset(key);
        }
    }

    [Fact]
    public async Task Each_tenant_has_its_own_counter()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var key = "IT-" + Guid.NewGuid().ToString("N");
        try
        {
            for (var i = 0; i < 5; i++)
                await Try(key, false);
            Assert.Equal(1, (await Try(key, false, tenantId: TenantId + 1)).Attempts);
            await Reset(key, TenantId + 1);
            Assert.Equal(LoginAttemptStatus.CaptchaRequired, (await Try(key, false)).Status);
        }
        finally
        {
            await Reset(key);
            await Reset(key, TenantId + 1);
        }
    }
}
