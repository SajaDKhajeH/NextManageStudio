using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication.Commands.VerifyOTP;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Services.Logging;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Login audit log against a real SQL Server. Opt-in (<c>STUDIO_INTEGRATION_DB</c>; the database must have all
/// migrations applied, incl. <c>AddLoginAuditLog</c>). The audit writer commits in its own scope, so these tests delete
/// the rows they created (by their tenant ids) in <c>finally</c>; the tenant used by the end-to-end test is rolled back.
/// </summary>
public class LoginAuditIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private static DbContextOptions<StudioDbContext> Options() =>
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options;

    private sealed class MutableTenant : ICurrentTenantService
    {
        public int TenantId { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = TenantId };
    }

    private sealed class FakeClient(string ip, string userAgent) : IClientInfoAccessor
    {
        public string IpAddress { get; } = ip;
        public string UserAgent { get; } = userAgent;
    }

    /// <summary>Collects what the writer logs — it swallows write failures by design, so the tests must look.</summary>
    private sealed class CapturingLogger<T> : Microsoft.Extensions.Logging.ILogger<T>
    {
        public List<string> Errors { get; } = [];
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(Microsoft.Extensions.Logging.LogLevel logLevel) => true;
        public void Log<TState>(Microsoft.Extensions.Logging.LogLevel logLevel, Microsoft.Extensions.Logging.EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (logLevel >= Microsoft.Extensions.Logging.LogLevel.Warning)
                Errors.Add(formatter(state, exception) + " " + exception);
        }
    }

    private sealed class NoPlatformAccounts : Microsoft.Extensions.Options.IOptionsMonitor<Studio.Application.Features.Authentication.PlatformOptions>
    {
        public Studio.Application.Features.Authentication.PlatformOptions CurrentValue { get; } = new();
        public Studio.Application.Features.Authentication.PlatformOptions Get(string name) => CurrentValue;
        public IDisposable OnChange(Action<Studio.Application.Features.Authentication.PlatformOptions, string> listener) => null;
    }

    private sealed class FakeTokens : ITokenIssuer
    {
        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => "token-for-" + user.UserName;
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc)
            => throw new NotSupportedException();
    }

    /// <summary>Services as the API wires them: the audit logger resolves its own tenant-scoped unit of work per call.</summary>
    private static ServiceProvider Services(MutableTenant tenant, IClientInfoAccessor client) =>
        new ServiceCollection()
            .AddSingleton<ICurrentTenantService>(tenant)
            .AddSingleton(client)
            .AddScoped(_ => new StudioDbContext(Options(), TestStudioDbContext.NoUserService, tenant))
            .AddScoped<IStudioUnitOfWork>(sp => new StudioUnitOfWork(sp.GetRequiredService<StudioDbContext>(), NullLogger<StudioUnitOfWork>.Instance))
            .BuildServiceProvider();

    private static (StudioDbContext Db, StudioUnitOfWork Uow) OpenFor(int tenantId)
    {
        var db = new StudioDbContext(Options(), TestStudioDbContext.NoUserService, new MutableTenant { TenantId = tenantId });
        return (db, new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance));
    }

    private static async Task DeleteRowsAsync(params int[] tenantIds)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = $"DELETE FROM base.LoginAuditLog WHERE TenantId IN ({string.Join(",", tenantIds)})";
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Writer_stamps_the_tenant_and_reports_filter_page_summarize_and_never_cross_tenants()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var tenantA = Random.Shared.Next(900_000_000, 999_999_000);
        var tenantB = tenantA + 1;
        try
        {
            var writerLog = new CapturingLogger<LoginAuditLogger>();
            async Task WriteAs(int tenantId, string ip, params LoginAuditEntry[] entries)
            {
                var tenant = new MutableTenant { TenantId = tenantId };
                await using var provider = Services(tenant, new FakeClient(ip, "UA/1.0"));
                var writer = new LoginAuditLogger(provider.GetRequiredService<IServiceScopeFactory>(), provider.GetRequiredService<IClientInfoAccessor>(),
                    writerLog, new Studio.UnitTests.Security.SessionDoubles.Monitor<Studio.Application.Features.Authentication.SecurityAuditOptions>(new()));
                foreach (var entry in entries)
                    await writer.LogAsync(entry);
            }

            await WriteAs(tenantA, "10.0.0.1",
                new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "alice", 11, Roles.Admin),
                new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "alice", 11, Roles.Admin),
                new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.RoleSelectionRequired, "bob", 12));
            await WriteAs(tenantA, "10.0.0.9",
                new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.WrongPassword, "alice", 11),
                new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.WrongPassword, "alice", 11),
                new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.UnknownUser, "mallory"),
                new LoginAuditEntry(LoginMethods.Otp, LoginOutcomes.InvalidOtp, "09120000000", 21),
                new LoginAuditEntry(LoginMethods.Otp, LoginOutcomes.Succeeded, "09120000000", 21));
            await WriteAs(tenantB, "10.0.0.1", new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "other-tenant", 99, Roles.Admin));

            Assert.True(writerLog.Errors.Count == 0, string.Join(Environment.NewLine + "---" + Environment.NewLine, writerLog.Errors));

            var (dbA, uowA) = OpenFor(tenantA);
            await using var _ = dbA;
            var logs = new GetLoginAuditLogsQueryHandler(uowA);
            var summary = new GetLoginAuditSummaryQueryHandler(uowA, new Studio.UnitTests.Security.SessionDoubles.Monitor<Studio.Application.Features.Authentication.SecurityAuditOptions>(new()));

            // tenant isolation + stamping
            var all = (await logs.Handle(new GetLoginAuditLogsQuery { PageSize = 100 }, default)).Data;
            Assert.Equal(8, all.TotalCount);
            Assert.DoesNotContain(all.Items, x => x.AttemptedIdentifier == "other-tenant");
            Assert.All(all.Items, x => Assert.Equal("UA/1.0", x.UserAgent));
            Assert.All(all.Items, x => Assert.Equal(DateTimeKind.Utc, x.OccurredAtUtc.Kind));
            Assert.Equal(8, await dbA.Set<LoginAuditLog>().IgnoreQueryFilters().CountAsync(x => x.TenantId == tenantA));
            Assert.Equal(all.Items.OrderByDescending(x => x.OccurredAtUtc).ThenByDescending(x => x.Id).Select(x => x.Id), all.Items.Select(x => x.Id));

            // filters
            Assert.Equal(3, (await logs.Handle(new GetLoginAuditLogsQuery { Succeeded = true }, default)).Data.TotalCount);
            Assert.Equal(4, (await logs.Handle(new GetLoginAuditLogsQuery { Succeeded = false }, default)).Data.TotalCount);
            Assert.Equal(2, (await logs.Handle(new GetLoginAuditLogsQuery { Outcome = LoginOutcomes.WrongPassword }, default)).Data.TotalCount);
            Assert.Equal(2, (await logs.Handle(new GetLoginAuditLogsQuery { Method = LoginMethods.Otp }, default)).Data.TotalCount);
            Assert.Equal(4, (await logs.Handle(new GetLoginAuditLogsQuery { UserId = 11 }, default)).Data.TotalCount);
            Assert.Equal(5, (await logs.Handle(new GetLoginAuditLogsQuery { IpAddress = "10.0.0.9" }, default)).Data.TotalCount);
            Assert.Equal(1, (await logs.Handle(new GetLoginAuditLogsQuery { SearchText = "mallory" }, default)).Data.TotalCount);
            Assert.Equal(0, (await logs.Handle(new GetLoginAuditLogsQuery { From = DateTimeOffset.UtcNow.AddMinutes(5) }, default)).Data.TotalCount);
            Assert.Equal(0, (await logs.Handle(new GetLoginAuditLogsQuery { To = DateTimeOffset.UtcNow.AddDays(-1) }, default)).Data.TotalCount);

            // paging: 3 + 3 + 2, no overlap
            var p0 = (await logs.Handle(new GetLoginAuditLogsQuery { PageIndex = 0, PageSize = 3 }, default)).Data;
            var p1 = (await logs.Handle(new GetLoginAuditLogsQuery { PageIndex = 1, PageSize = 3 }, default)).Data;
            var p2 = (await logs.Handle(new GetLoginAuditLogsQuery { PageIndex = 2, PageSize = 3 }, default)).Data;
            Assert.Equal([3, 3, 2], [p0.Items.Count(), p1.Items.Count(), p2.Items.Count()]);
            Assert.Equal(8, p0.Items.Concat(p1.Items).Concat(p2.Items).Select(x => x.Id).Distinct().Count());

            // summary
            var s = (await summary.Handle(new GetLoginAuditSummaryQuery(), default)).Data;
            Assert.Equal(8, s.Total);
            Assert.Equal(3, s.Succeeded);
            Assert.Equal(4, s.Failed);
            Assert.Equal(1, s.RoleSelectionRequired);
            Assert.Equal(2, s.UniqueUsers); // alice (11) and customer (21)
            Assert.Equal("Succeeded", s.ByOutcome[0].Key);
            Assert.Equal(["Password", "Otp"], s.ByMethod.Select(x => x.Key));
            Assert.Equal(("10.0.0.9", 4), (s.TopFailedIpAddresses[0].Value, s.TopFailedIpAddresses[0].FailedCount));
            Assert.Equal(("alice", 2), (s.TopFailedIdentifiers[0].Value, s.TopFailedIdentifiers[0].FailedCount));
            Assert.Equal(8, s.Daily.Sum(d => d.Succeeded + d.Failed) + s.RoleSelectionRequired);
            Assert.Equal(1, (await summary.Handle(new GetLoginAuditSummaryQuery { Method = LoginMethods.Otp }, default)).Data.Failed);

            // period guard when only the (too old) start is given
            var tooLong = await summary.Handle(new GetLoginAuditSummaryQuery { From = DateTimeOffset.UtcNow.AddDays(-400) }, default);
            Assert.False(tooLong.Success);
        }
        finally
        {
            await DeleteRowsAsync(tenantA, tenantB);
        }
    }

    [Fact]
    public async Task Sign_in_handlers_record_every_outcome_with_the_client_details()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var tenant = new MutableTenant();
        await using var provider = Services(tenant, new FakeClient("203.0.113.7", "Mozilla/5.0 (test)"));
        var audit = new LoginAuditLogger(provider.GetRequiredService<IServiceScopeFactory>(), provider.GetRequiredService<IClientInfoAccessor>(),
            NullLogger<LoginAuditLogger>.Instance, new Studio.UnitTests.Security.SessionDoubles.Monitor<Studio.Application.Features.Authentication.SecurityAuditOptions>(new()));

        await using var db = new StudioDbContext(Options(), TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var hasher = new Pbkdf2PasswordHasher();
        var domain = $"audit-{Guid.NewGuid():N}"[..20] + ".test";

        await using var outer = await uow.BeginTransactionAsync(default);
        var tenantId = 0;
        try
        {
            var created = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("audit test", "09120000000", domain, "audit test", ""), default);
            Assert.True(created.Success, created.Message);
            tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);
            tenant.TenantId = tenantId; // the audit writer's own scope resolves the same request tenant

            var login = new AuthenticationQueryHandler(uow, hasher, new FakeTokens(), audit, NullLogger<AuthenticationQueryHandler>.Instance, new NoPlatformAccounts(),
                null!, null!, null!, Microsoft.Extensions.Options.Options.Create(new LoginThrottleOptions()), TimeProvider.System,
                Studio.UnitTests.Security.SessionDoubles.Issuer(),
                Studio.UnitTests.Security.SessionDoubles.TwoFactorOff(), null!,
                Microsoft.Extensions.Options.Options.Create(new PasswordChangeOptions()), null!);
            var adminName = created.Data.AdminUserName;

            var ok = await login.Handle(new LoginQuery(adminName, created.Data.AdminPassword, ""), default);
            var wrong = await login.Handle(new LoginQuery(adminName, "definitely-wrong-password", ""), default);
            var unknown = await login.Handle(new LoginQuery("no-such-user", "x", ""), default);
            var badRole = await login.Handle(new LoginQuery(adminName, "x", "NotARole"), default);
            var verify = await new VerifyOTPCommandHandler(uow, null!, new FakeTokens(), audit, null!, null!, TimeProvider.System)
                .Handle(new VerifyOTPCommand("09350000001", 123456), default);

            Assert.True(ok.Success, ok.Message);
            Assert.NotNull(ok.Data.Token);
            Assert.False(wrong.Success);
            Assert.False(unknown.Success);
            Assert.False(badRole.Success);
            Assert.False(verify.Success);

            var rows = (await new GetLoginAuditLogsQueryHandler(uow)
                .Handle(new GetLoginAuditLogsQuery { PageSize = 100 }, default)).Data.Items.ToList();

            Assert.Equal(5, rows.Count);
            Assert.All(rows, r => Assert.Equal("203.0.113.7", r.IpAddress));
            Assert.All(rows, r => Assert.Equal("Mozilla/5.0 (test)", r.UserAgent));

            var success = rows.Single(r => r.Outcome == "Succeeded");
            Assert.Equal((adminName, "Password", "Admin"), (success.AttemptedIdentifier, success.Method, success.Role));
            Assert.Equal(ok.Data.Id, success.UserId);
            Assert.True(success.IsSuccess);

            var wrongRow = rows.Single(r => r.Outcome == "WrongPassword");
            Assert.Equal(ok.Data.Id, wrongRow.UserId);
            Assert.False(wrongRow.IsSuccess);

            Assert.Equal("no-such-user", rows.Single(r => r.Outcome == "UnknownUser" && r.Method == "Password").AttemptedIdentifier);
            Assert.Equal(adminName, rows.Single(r => r.Outcome == "InvalidRole").AttemptedIdentifier);

            var otp = rows.Single(r => r.Method == "Otp");
            Assert.Equal(("UnknownUser", "09350000001", (long?)null), (otp.Outcome, otp.AttemptedIdentifier, otp.UserId));

            // never persisted: passwords / codes
            var stored = await db.Set<LoginAuditLog>().IgnoreQueryFilters().Where(x => x.TenantId == tenantId).ToListAsync();
            Assert.DoesNotContain(stored, x => (x.AttemptedIdentifier ?? "").Contains("wrong-password") || (x.AttemptedIdentifier ?? "") == created.Data.AdminPassword);
        }
        finally
        {
            await outer.RollbackAsync();
            if (tenantId != 0)
                await DeleteRowsAsync(tenantId);
        }
    }
}
