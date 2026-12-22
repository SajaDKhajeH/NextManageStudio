using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// AUTH 1: the session store against a real SQL Server. Opt-in: runs only when <c>STUDIO_INTEGRATION_DB</c> holds a
/// connection string of a migrated database. Removes what it writes.
/// </summary>
public class UserSessionStoreIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int TenantId = 987_655; // the two tables have no foreign key

    private static StudioDbContext NewContext() => new(
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
        TestStudioDbContext.NoUserService,
        TestStudioDbContext.NoTenantService);

    private static StudioDbContext NewTenantContext(int tenantId)
    {
        var db = NewContext();
        new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance).UseTenant(tenantId);
        return db;
    }

    private static UserSessionStore Store(StudioDbContext db, bool enabled = true)
        => new(db, new SessionDoubles.Monitor<AuthSessionOptions>(new AuthSessionOptions { Enabled = enabled }));

    private static UserSession Session(string hash) => new()
    {
        Sid = Guid.NewGuid(), UserId = 1, UserRoleId = 1,
        RefreshKeyHash = SessionSecrets.Hash(SessionSecrets.New()), RefreshTokenHash = hash,
        CreatedUtc = DateTime.UtcNow, LastSeenUtc = DateTime.UtcNow,
        IdleExpiresUtc = DateTime.UtcNow.AddHours(1), AbsoluteExpiresUtc = DateTime.UtcNow.AddHours(2)
    };

    [Fact]
    public async Task Parallel_refreshes_and_ticket_redemptions_have_one_winner()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var current = SessionSecrets.Hash("current");
        var session = Session(current);
        var ticket = new LoginTicket
        {
            TokenHash = SessionSecrets.Hash(SessionSecrets.New()), UserId = 1, ExpiresUtc = DateTime.UtcNow.AddMinutes(5)
        };
        try
        {
            await using (var db = NewTenantContext(TenantId))
            {
                var store = Store(db);
                store.Add(session);
                store.Add(ticket);
                await db.SaveChangesAsync();
            }

            var rotations = await Task.WhenAll(Enumerable.Range(0, 20).Select(async i =>
            {
                await using var db = NewTenantContext(TenantId);
                return await Store(db).TryRotateAsync(session.Id, current, SessionSecrets.Hash("next" + i),
                    DateTime.UtcNow, DateTime.UtcNow.AddHours(1), default);
            }));
            var redemptions = await Task.WhenAll(Enumerable.Range(0, 20).Select(async _ =>
            {
                await using var db = NewTenantContext(TenantId);
                return await Store(db).TryConsumeTicketAsync(ticket.Id, default);
            }));

            Assert.Equal(1, rotations.Count(x => x));
            Assert.Equal(1, redemptions.Count(x => x));

            // Another tenant sees nothing of it.
            await using var other = NewTenantContext(TenantId + 1);
            Assert.Null(await Store(other).FindByRefreshKeyAsync(session.RefreshKeyHash, default));
        }
        finally
        {
            await using var db = NewTenantContext(TenantId);
            await db.Set<UserSession>().ExecuteDeleteAsync();
            await db.Set<LoginTicket>().ExecuteDeleteAsync();
        }
    }

    private sealed class Tokens : ITokenIssuer
    {
        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => "legacy";
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc) => sid.ToString();
    }

    private sealed class NoAudit : Studio.Application.Common.Interfaces.Logging.ILoginAuditLogger
    {
        public List<Studio.Application.Common.Interfaces.Logging.SecurityAuditEntry> Events { get; } = [];

        public Task LogEventAsync(Studio.Application.Common.Interfaces.Logging.SecurityAuditEntry entry)
        {
            Events.Add(entry);
            return Task.CompletedTask;
        }

        public Task LogAsync(Studio.Application.Common.Interfaces.Logging.LoginAuditEntry entry, CancellationToken ct = default)
            => Task.CompletedTask;
    }

    /// <summary>Sign-in, validity check and a password change, in a transaction that is rolled back.</summary>
    [Fact]
    public async Task A_session_is_valid_until_its_password_is_replaced()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        await using var db = NewContext();
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var hasher = new Pbkdf2PasswordHasher();
        var store = Store(db);
        var issuer = SessionDoubles.Issuer(enabled: true, store, new Tokens());
        var domain = $"session-{Guid.NewGuid():N}"[..20] + ".test";

        await using var transaction = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("session test", "09120000000", domain, "session test", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(created.Data.TenantId);

            var login = new AuthenticationQueryHandler(uow, hasher, new Tokens(), new NoAudit(),
                NullLogger<AuthenticationQueryHandler>.Instance,
                new SessionDoubles.Monitor<PlatformOptions>(new PlatformOptions()), null!, null!, null!,
                Microsoft.Extensions.Options.Options.Create(new LoginThrottleOptions()), TimeProvider.System, issuer,
                SessionDoubles.TwoFactorOff(), null!,
                Microsoft.Extensions.Options.Options.Create(new PasswordChangeOptions()), null!);
            var signedIn = await login.Handle(
                new LoginQuery(created.Data.AdminUserName, created.Data.AdminPassword, ""), default);
            Assert.True(signedIn.Success, signedIn.Message);
            Assert.NotNull(signedIn.Data.RefreshToken);

            var sid = Guid.Parse(signedIn.Data.Token);
            var userId = signedIn.Data.Id;
            var userRoleId = signedIn.Data.Roles.Single().UserRoleId;
            Task<bool> Valid(long roleId) => store.IsValidAsync(userId, roleId, sid, DateTime.UtcNow, default);

            Assert.True(await Valid(userRoleId));
            Assert.False(await Valid(userRoleId + 1));
            Assert.False(await store.IsValidAsync(userId, userRoleId, sid, DateTime.UtcNow.AddDays(1), default));
            Assert.Single((await store.FindUserAsync(userId, default))!.Roles);
            Assert.Single(await store.ListActiveAsync(userId, DateTime.UtcNow, default));

            // Switched off, a password change leaves the session tables alone.
            await Store(db, enabled: false).StageRevokeAllAsync(userId, null, "test", DateTime.UtcNow, default);
            await db.SaveChangesAsync();
            Assert.True(await Valid(userRoleId));

            var changed = await new SetTenantUserPasswordCommandHandler(uow, hasher,
                    NullLogger<SetTenantUserPasswordCommandHandler>.Instance, store, TimeProvider.System, new NoAudit())
                .Handle(new SetTenantUserPasswordCommand(created.Data.TenantId, userId, "Another-s3cret"), default);
            Assert.True(changed.Success, changed.Message);

            Assert.False(await Valid(userRoleId));
            Assert.Empty(await store.ListActiveAsync(userId, DateTime.UtcNow, default));
        }
        finally
        {
            await transaction.RollbackAsync();
        }
    }
}
