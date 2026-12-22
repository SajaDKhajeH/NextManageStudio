using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;
using Studio.Application.Services.Logging;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.BackgroundServices;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// AUTH 5 against a real SQL Server: the cleanup job and the security events of the sign-in log. Opt-in
/// (<c>STUDIO_INTEGRATION_DB</c>, all migrations applied). The job works on <b>every</b> tenant, so its test is skipped
/// when the database already holds a row old enough to be deleted. The tests remove what they created.
/// </summary>
public class AuthCleanupIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class MutableTenant : ICurrentTenantService
    {
        public int TenantId { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = TenantId };
    }

    private sealed class Client : IClientInfoAccessor
    {
        public string IpAddress => "203.0.113.5";
        public string UserAgent => "test";
    }

    private static StudioDbContext NewContext(ICurrentTenantService? tenant = null) => new(
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
        TestStudioDbContext.NoUserService,
        tenant ?? TestStudioDbContext.NoTenantService);

    private static ServiceProvider Services(MutableTenant tenant, AuthCleanupOptions cleanup) =>
        new ServiceCollection()
            .AddSingleton<ICurrentTenantService>(tenant)
            .AddSingleton<IClientInfoAccessor>(new Client())
            .AddScoped(_ => NewContext(tenant))
            .AddScoped<IStudioUnitOfWork>(sp => new StudioUnitOfWork(sp.GetRequiredService<StudioDbContext>(), NullLogger<StudioUnitOfWork>.Instance))
            .AddScoped<IAuthDataCleanupStore, AuthDataCleanupStore>()
            .AddSingleton<IOptionsMonitor<AuthCleanupOptions>>(new SessionDoubles.Monitor<AuthCleanupOptions>(cleanup))
            .AddSingleton(Options.Create(new LoginThrottleOptions()))
            .AddScoped<AuthDataCleanup>()
            .BuildServiceProvider();

    private static AuthCleanupWorker Worker(IServiceProvider services) => new(services,
        services.GetRequiredService<IOptionsMonitor<AuthCleanupOptions>>(), NullLogger<AuthCleanupWorker>.Instance);

    /// <summary>The job would delete nothing that is already there: every row in its tables is recent.</summary>
    private static async Task<bool> HasNothingOldToLose()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return false;
        await using var db = NewContext();
        var old = await db.Database.SqlQueryRaw<int>("""
            SELECT CASE WHEN EXISTS (SELECT 1 FROM base.UserSession WHERE CreatedUtc < DATEADD(day, -29, SYSUTCDATETIME()))
                          OR EXISTS (SELECT 1 FROM base.LoginTicket WHERE ExpiresUtc < DATEADD(day, -29, SYSUTCDATETIME()))
                          OR EXISTS (SELECT 1 FROM base.TrustedDevice WHERE ExpiresUtc < DATEADD(day, -29, SYSUTCDATETIME()))
                          OR EXISTS (SELECT 1 FROM base.LoginThrottle WHERE LastAttemptUtc < DATEADD(day, -29, SYSUTCDATETIME()))
                          OR EXISTS (SELECT 1 FROM base.LoginAuditLog WHERE OccurredAtUtc < DATEADD(day, -364, SYSUTCDATETIME()))
                        THEN 1 ELSE 0 END AS [Value]
            """).ToListAsync();
        return old[0] == 0;
    }

    private static async Task<int> CreateTenant(string name)
    {
        await using var db = NewContext();
        var key = Guid.NewGuid().ToString("N");
        var tenant = new Tenant
        {
            ApiKey = key, FullName = name, Mobile = "09120000000", Tel = "", PostalCode = "", State = "", City = "",
            WebsiteUrl = "", DomainName = key[..12] + ".test", BusinessName = name, Address = "",
            CreationTime = DateTime.UtcNow, Active = name == "A" // the inactive one is cleaned too
        };
        db.Add(tenant);
        await db.SaveChangesAsync();
        return tenant.Id;
    }

    private static string Hash() => Guid.NewGuid().ToString("N") + Guid.NewGuid().ToString("N");

    private static UserSession Session(int tenantId, string name, DateTime idle, DateTime absolute, DateTime? revoked = null) => new()
    {
        TenantId = tenantId, Sid = Guid.NewGuid(), UserId = 1, UserRoleId = 1, UserAgent = name,
        RefreshKeyHash = Hash(), RefreshTokenHash = Hash(), CreatedUtc = idle.AddDays(-1), LastSeenUtc = idle.AddDays(-1),
        IdleExpiresUtc = idle, AbsoluteExpiresUtc = absolute, RevokedUtc = revoked
    };

    private static async Task Seed(int tenantId, DateTime now)
    {
        DateTime old = now.AddDays(-31), recent = now.AddDays(-29), ahead = now.AddDays(1);
        await using var db = NewContext(new MutableTenant { TenantId = tenantId });

        db.AddRange(
            Session(tenantId, "old-revoked", ahead, ahead, revoked: old),
            Session(tenantId, "old-idle", old, ahead),
            Session(tenantId, "old-absolute", old, old),
            Session(tenantId, "live", ahead, ahead),
            Session(tenantId, "recently-revoked", ahead, ahead, revoked: recent),
            Session(tenantId, "recently-idle", recent, ahead));
        foreach (var (at, name) in new[] { (old, "old"), (recent, "recent") })
        {
            db.Add(new LoginTicket { TenantId = tenantId, TokenHash = Hash(), UserId = 1, ExpiresUtc = at });
            db.Add(new TrustedDevice
            {
                TenantId = tenantId, UserId = 1, TokenHash = Hash(), PasswordStamp = Hash(), CreatedUtc = at, ExpiresUtc = at
            });
            db.Add(new LoginThrottle { TenantId = tenantId, UserNameKey = name, AttemptCount = 1, LastAttemptUtc = at });
        }
        db.Add(new LoginThrottle
        {
            TenantId = tenantId, UserNameKey = "old-but-paused", AttemptCount = 10, LastAttemptUtc = old, BlockedUntilUtc = ahead
        });
        db.AddRange(
            Audit(tenantId, now.AddDays(-366), null), Audit(tenantId, now.AddDays(-366), SecurityEvents.PasswordChanged),
            Audit(tenantId, now.AddDays(-400), null), Audit(tenantId, now.AddDays(-364), null));
        await db.SaveChangesAsync();
    }

    private static LoginAuditLog Audit(int tenantId, DateTime at, SecurityEvents? securityEvent) => new()
    {
        TenantId = tenantId, OccurredAtUtc = at, Method = LoginMethods.Password, EventType = securityEvent,
        Outcome = securityEvent == null ? LoginOutcomes.Succeeded : LoginOutcomes.SecurityEvent
    };

    /// <summary>Sessions, tickets, devices, throttle counters, sign-in log rows.</summary>
    private static async Task<(int, int, int, int, int)> Count(int tenantId)
    {
        await using var db = NewContext(new MutableTenant { TenantId = tenantId });
        return (await db.Set<UserSession>().CountAsync(), await db.Set<LoginTicket>().CountAsync(),
            await db.Set<TrustedDevice>().CountAsync(), await db.Set<LoginThrottle>().CountAsync(),
            await db.Set<LoginAuditLog>().CountAsync());
    }

    private static async Task Remove(params int[] tenantIds)
    {
        await using var db = NewContext();
        foreach (var id in tenantIds)
            foreach (var table in new[] { "UserSession", "LoginTicket", "TrustedDevice", "LoginThrottle", "LoginAuditLog" })
                await db.Database.ExecuteSqlRawAsync($"DELETE FROM base.{table} WHERE TenantId = {{0}}", id);
        await db.Set<Tenant>().Where(x => tenantIds.Contains(x.Id)).ExecuteDeleteAsync();
    }

    private static readonly (int, int, int, int, int) Seeded = (6, 2, 2, 3, 4);
    private static readonly (int, int, int, int, int) Cleaned = (3, 1, 1, 2, 1);

    [Fact]
    public async Task The_job_deletes_only_what_ended_long_ago_in_batches_per_tenant_and_shares_the_work()
    {
        if (!await HasNothingOldToLose())
            return;

        var now = DateTime.UtcNow;
        var a = await CreateTenant("A");
        var b = await CreateTenant("B");
        var key = new DataProtectionKey { FriendlyName = "cleanup-test", Xml = "<key/>" };
        try
        {
            await using (var db = NewContext())
            {
                db.Add(key);
                await db.SaveChangesAsync();
            }
            await Seed(a, now);
            await Seed(b, now);
            var tenant = new MutableTenant();

            await using (var off = Services(tenant, new AuthCleanupOptions()))
                await Worker(off).RunOnceAsync(default);
            Assert.Equal(Seeded, await Count(a));
            Assert.Equal(Seeded, await Count(b));

            await using var on = Services(tenant, new AuthCleanupOptions { Enabled = true, BatchSize = 1 });

            // Another instance holds tenant A: it is skipped, B is still cleaned.
            await using (var held = await WorkerInstanceLock.TryAcquireAsync(on, $"auth-cleanup:{a}", NullLogger.Instance, default))
            {
                Assert.NotNull(held);
                await Worker(on).RunOnceAsync(default);
                Assert.Equal(Seeded, await Count(a));
                Assert.Equal(Cleaned, await Count(b));
            }

            await Task.WhenAll(Worker(on).RunOnceAsync(default), Worker(on).RunOnceAsync(default));
            Assert.Equal(Cleaned, await Count(a));
            Assert.Equal(Cleaned, await Count(b));

            await using (var db = NewContext(new MutableTenant { TenantId = a }))
            {
                Assert.Equal(["live", "recently-idle", "recently-revoked"],
                    await db.Set<UserSession>().Select(x => x.UserAgent).OrderBy(x => x).ToListAsync());
                Assert.Equal(["old-but-paused", "recent"],
                    await db.Set<LoginThrottle>().Select(x => x.UserNameKey).OrderBy(x => x).ToListAsync());
                Assert.True(await db.Set<DataProtectionKey>().AnyAsync(x => x.Id == key.Id));
            }
        }
        finally
        {
            await using (var db = NewContext())
                await db.Set<DataProtectionKey>().Where(x => x.FriendlyName == "cleanup-test").ExecuteDeleteAsync();
            await Remove(a, b);
        }
    }

    [Fact]
    public async Task Security_events_are_stored_listed_on_request_and_never_counted()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        const int own = 987_651, other = 987_652;
        var tenant = new MutableTenant { TenantId = own };
        await using var services = Services(tenant, new AuthCleanupOptions());
        var on = new SessionDoubles.Monitor<SecurityAuditOptions>(new SecurityAuditOptions { Enabled = true });
        var logger = new LoginAuditLogger(services.GetRequiredService<IServiceScopeFactory>(), new Client(),
            NullLogger<LoginAuditLogger>.Instance, on);
        try
        {
            await logger.LogAsync(new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "staff", 1));
            await logger.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordSetByAdmin, 1, ActorUserId: 2));
            // A platform admin acts on another studio than the one whose domain was used.
            await logger.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordSetByPlatform, 3, TenantId: other,
                Identifier: "theirs"));

            await using var scope = services.CreateAsyncScope();
            var uow = scope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>();
            async Task<List<LoginAuditLogDto>> List(GetLoginAuditLogsQuery query)
                => (await new GetLoginAuditLogsQueryHandler(uow).Handle(query, default)).Data.Items.ToList();

            Assert.Null(Assert.Single(await List(new GetLoginAuditLogsQuery())).EventType);
            var security = Assert.Single(await List(new GetLoginAuditLogsQuery { Category = LoginAuditCategory.Security }));
            Assert.Equal("PasswordSetByAdmin", security.EventType);
            Assert.False(security.IsSuccess);
            Assert.Equal(2, (await List(new GetLoginAuditLogsQuery { Category = LoginAuditCategory.All })).Count);
            Assert.Single(await List(new GetLoginAuditLogsQuery { EventType = SecurityEvents.PasswordSetByAdmin }));
            Assert.Empty(await List(new GetLoginAuditLogsQuery { EventType = SecurityEvents.AccountPaused }));

            var summary = (await new GetLoginAuditSummaryQueryHandler(uow, on)
                .Handle(new GetLoginAuditSummaryQuery(), default)).Data;
            Assert.True(summary.SecurityEventsAvailable);
            Assert.Equal((1, 1, 0), (summary.Total, summary.Succeeded, summary.Failed));
            Assert.Equal(1, summary.Daily.Sum(x => x.Succeeded + x.Failed));

            tenant.TenantId = other;
            await using var theirScope = services.CreateAsyncScope();
            var theirs = await theirScope.ServiceProvider.GetRequiredService<IStudioUnitOfWork>().LoginAuditLogs
                .AsNoTracking().SingleAsync();
            Assert.Equal(("theirs", SecurityEvents.PasswordSetByPlatform), (theirs.AttemptedIdentifier, theirs.EventType));
        }
        finally
        {
            await Remove(own, other);
        }
    }
}
