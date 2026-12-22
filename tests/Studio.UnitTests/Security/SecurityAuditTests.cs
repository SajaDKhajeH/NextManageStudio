using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;
using Studio.Application.Services.Logging;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Security;

/// <summary>Records what would be written to the sign-in log.</summary>
internal sealed class RecordingAudit : ILoginAuditLogger
{
    public List<SecurityAuditEntry> Events { get; } = [];
    public Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default) => Task.CompletedTask;

    public Task LogEventAsync(SecurityAuditEntry entry)
    {
        Events.Add(entry);
        return Task.CompletedTask;
    }
}

/// <summary>AUTH 5: security events and the cleanup rules. The SQL itself is in the integration test.</summary>
public class SecurityAuditTests
{
    private sealed class CountingScopeFactory : IServiceScopeFactory
    {
        public int Scopes { get; private set; }

        public IServiceScope CreateScope()
        {
            Scopes++;
            throw new InvalidOperationException("database is down");
        }
    }

    private sealed class NoClient : IClientInfoAccessor
    {
        public string IpAddress => null!;
        public string UserAgent => null!;
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task An_event_is_written_only_when_switched_on_and_a_failure_is_swallowed(bool enabled, int writes)
    {
        var scopes = new CountingScopeFactory();
        var logger = new LoginAuditLogger(scopes, new NoClient(), NullLogger<LoginAuditLogger>.Instance,
            new SessionDoubles.Monitor<SecurityAuditOptions>(new SecurityAuditOptions { Enabled = enabled }));

        await logger.LogEventAsync(new SecurityAuditEntry(SecurityEvents.PasswordChanged, 10));

        Assert.Equal(writes, scopes.Scopes);
    }

    [Fact]
    public void The_profile_lists_no_security_event_as_a_sign_in()
    {
        var log = new[]
        {
            new LoginAuditLog { Id = 1, UserId = 10, Method = LoginMethods.Password, Outcome = LoginOutcomes.Succeeded },
            // Even a row that claimed a successful outcome would be left out: the event type decides.
            new LoginAuditLog { Id = 2, UserId = 10, Method = LoginMethods.Password, Outcome = LoginOutcomes.Succeeded,
                EventType = SecurityEvents.PasswordChanged }
        }.AsQueryable();

        Assert.Equal(1, Assert.Single(AccountQueriesHandler.Own(log, 10)).Id);
    }

    [Fact]
    public void A_security_event_is_neither_a_success_nor_a_failure()
        => Assert.False(Studio.Application.Features.LoginAudit.LoginAuditRules.IsFailure(LoginOutcomes.SecurityEvent));

    [Fact]
    public void The_log_query_asks_for_sign_ins_unless_told_otherwise()
        => Assert.Equal(LoginAuditCategory.SignIns, new GetLoginAuditLogsQuery().Category);

    private sealed class CountingStore : IAuthDataCleanupStore
    {
        public List<AuthDataKind> Calls { get; } = [];
        public int Full { get; set; }

        public Task<int> DeleteBatchAsync(AuthDataKind kind, int tenantId, DateTime cutoffUtc, DateTime utcNow,
            int batchSize, CancellationToken ct)
        {
            Calls.Add(kind);
            return Task.FromResult(Full-- > 0 ? batchSize : 0);
        }
    }

    private static AuthDataCleanup Cleanup(CountingStore store, AuthCleanupOptions settings)
        => new(store, new SessionDoubles.Monitor<AuthCleanupOptions>(settings), Options.Create(new LoginThrottleOptions()));

    [Fact]
    public async Task Nothing_is_deleted_while_the_cleanup_is_off()
    {
        var store = new CountingStore();

        await Cleanup(store, new AuthCleanupOptions()).RunAsync(1, DateTime.UtcNow, default);

        Assert.Empty(store.Calls);
    }

    [Fact]
    public async Task A_full_batch_is_followed_by_another()
    {
        var store = new CountingStore { Full = 2 };

        var deleted = await Cleanup(store, new AuthCleanupOptions { Enabled = true, BatchSize = 5 })
            .RunAsync(1, DateTime.UtcNow, default);

        Assert.Equal(10, deleted[AuthDataKind.EndedSessions]);
        Assert.Equal(3, store.Calls.Count(x => x == AuthDataKind.EndedSessions));
        Assert.Equal(Enum.GetValues<AuthDataKind>(), store.Calls.Distinct());
    }

    [Fact]
    public void A_throttle_counter_is_never_deleted_before_the_throttle_would_forget_it()
    {
        var now = new DateTime(2027, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var settings = new AuthCleanupOptions { LoginThrottleDays = 1 };

        var cutoff = AuthDataCleanup.Cutoff(AuthDataKind.StaleLoginThrottles, settings,
            new LoginThrottleOptions { ForgetAfterHours = 72 }, now);

        Assert.Equal(now.AddHours(-72), cutoff);
    }

    [Fact]
    public void The_defaults_are_the_agreed_retention_and_both_switches_are_off()
    {
        var cleanup = new AuthCleanupOptions();

        Assert.False(cleanup.Enabled);
        Assert.False(new SecurityAuditOptions().Enabled);
        Assert.Equal((30, 30, 30, 30, 365), (cleanup.SessionDays, cleanup.LoginTicketDays, cleanup.TrustedDeviceDays,
            cleanup.LoginThrottleDays, cleanup.AuditDays));
    }
}
