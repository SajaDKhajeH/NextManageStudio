using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// AUTH 2: the single-use writes and the key ring against a real SQL Server. Opt-in: runs only when
/// <c>STUDIO_INTEGRATION_DB</c> holds a connection string of a migrated database. Removes what it writes (the Data
/// Protection keys stay, as in production).
/// </summary>
public class TwoFactorStoreIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int TenantId = 987_656; // these tables have no foreign key

    private static StudioDbContext NewTenantContext(int tenantId)
    {
        var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService,
            TestStudioDbContext.NoTenantService);
        new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance).UseTenant(tenantId);
        return db;
    }

    private static async Task<int> WinnersOfTwenty(Func<TwoFactorStore, Task<bool>> attempt)
    {
        var results = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
        {
            await using var db = NewTenantContext(TenantId);
            return await attempt(new TwoFactorStore(db));
        }));
        return results.Count(x => x);
    }

    [Fact]
    public async Task Codes_and_tickets_are_used_once_and_stay_in_their_tenant()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var row = new UserTwoFactor { UserId = 1, Secret = "protected" };
        var ticket = new LoginTicket
        {
            TokenHash = SessionSecrets.Hash(SessionSecrets.New()), UserId = 1, AwaitingSecondFactor = true,
            ExpiresUtc = DateTime.UtcNow.AddMinutes(5)
        };
        var codeHash = SessionSecrets.Hash("CODE");
        try
        {
            await using (var db = NewTenantContext(TenantId))
            {
                var store = new TwoFactorStore(db);
                store.Add(row);
                db.Set<LoginTicket>().Add(ticket);
                await store.StageReplaceRecoveryCodesAsync(1, [codeHash], default);
                store.Add(new TrustedDevice
                {
                    UserId = 1, TokenHash = SessionSecrets.Hash("device"), PasswordStamp = SessionSecrets.Hash("stamp"),
                    CreatedUtc = DateTime.UtcNow, ExpiresUtc = DateTime.UtcNow.AddDays(30)
                });
                await db.SaveChangesAsync();
            }

            Assert.Equal(1, await WinnersOfTwenty(s => s.TryUseTimeStepAsync(row.Id, 100, default)));
            Assert.Equal(0, await WinnersOfTwenty(s => s.TryUseTimeStepAsync(row.Id, 99, default)));
            Assert.Equal(5, await WinnersOfTwenty(s => s.TryRegisterTicketAttemptAsync(ticket.Id, 5, default)));
            Assert.Equal(1, await WinnersOfTwenty(s => s.TryPassTicketAsync(ticket.Id, default)));
            Assert.Equal(1, await WinnersOfTwenty(s => s.TryUseRecoveryCodeAsync(1, codeHash, DateTime.UtcNow, default)));

            await using (var db = NewTenantContext(TenantId))
            {
                var store = new TwoFactorStore(db);
                Assert.Equal(0, await store.CountRecoveryCodesAsync(1, default));
                Assert.True(await store.IsTrustedDeviceAsync(1, SessionSecrets.Hash("device"),
                    SessionSecrets.Hash("stamp"), DateTime.UtcNow, default));
                Assert.False(await store.IsTrustedDeviceAsync(1, SessionSecrets.Hash("device"),
                    SessionSecrets.Hash("new password"), DateTime.UtcNow, default));
            }

            await using var other = NewTenantContext(TenantId + 1);
            Assert.Null(await new TwoFactorStore(other).FindAsync(1, default));
        }
        finally
        {
            await using var db = NewTenantContext(TenantId);
            await db.Set<UserTwoFactor>().ExecuteDeleteAsync();
            await db.Set<UserRecoveryCode>().ExecuteDeleteAsync();
            await db.Set<TrustedDevice>().ExecuteDeleteAsync();
            await db.Set<LoginTicket>().ExecuteDeleteAsync();
        }
    }

    [Fact]
    public async Task A_secret_protected_before_a_restart_is_read_after_it_with_keys_from_the_database()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        // Each provider stands for one process: nothing but the database connects them.
        static ServiceProvider Process()
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddSingleton(TestStudioDbContext.NoUserService);
            services.AddSingleton(TestStudioDbContext.NoTenantService);
            services.AddDbContext<StudioDbContext>(o => o.UseSqlServer(ConnectionString));
            services.AddDataProtection().SetApplicationName("Studio.Api").PersistKeysToDbContext<StudioDbContext>();
            return services.BuildServiceProvider();
        }

        static TwoFactorCrypto Crypto(IServiceProvider provider)
            => new(provider.GetRequiredService<IDataProtectionProvider>());

        await using var before = Process();
        var protectedSecret = Crypto(before).Protect("JBSWY3DPEHPK3PXP");
        await using var after = Process();

        Assert.Equal("JBSWY3DPEHPK3PXP", Crypto(after).Unprotect(protectedSecret));
        await using var db = NewTenantContext(TenantId);
        Assert.True(await db.DataProtectionKeys.AnyAsync());
    }
}
