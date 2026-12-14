using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.LoginAudit;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;
using Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;
using Studio.Application.Services.Logging;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.LoginAudit;

/// <summary>Login audit log: row mapping, failure isolation, tenant filter, report folding and validation (no database).</summary>
public class LoginAuditTests
{
    private static readonly DateTime Now = new(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);

    // ---- writer ---------------------------------------------------------------------------------------------------

    [Fact]
    public void Row_carries_the_attempt_and_truncates_caller_controlled_text_to_the_column_sizes()
    {
        var entry = new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.WrongPassword, new string('u', 500), 7, Roles.Admin);

        var row = LoginAuditLogger.Build(entry, new string('1', 100), new string('a', 5000), Now);

        Assert.Equal(Now, row.OccurredAtUtc);
        Assert.Equal(LoginMethods.Password, row.Method);
        Assert.Equal(LoginOutcomes.WrongPassword, row.Outcome);
        Assert.Equal(7, row.UserId);
        Assert.Equal(Roles.Admin, row.Role);
        Assert.Equal(LoginAuditLog.IdentifierMaxLength, row.AttemptedIdentifier.Length);
        Assert.Equal(LoginAuditLog.IpAddressMaxLength, row.IpAddress.Length);
        Assert.Equal(LoginAuditLog.UserAgentMaxLength, row.UserAgent.Length);
        Assert.Equal(0, row.TenantId); // stamped by the tenant integrity interceptor from the request scope
    }

    [Theory]
    [InlineData(0)]
    [InlineData(400)]
    [InlineData(999)]
    public void Stored_time_is_truncated_to_the_second_so_it_never_lies_in_the_future(int milliseconds)
    {
        // datetime2(0) rounds to the nearest second: 12:00:00.9 would be stored as 12:00:01 and miss an "up to now" report.
        var now = Now.AddMilliseconds(milliseconds);

        var row = LoginAuditLogger.Build(new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "a"), null, null, now);

        Assert.Equal(Now, row.OccurredAtUtc);
        Assert.Equal(DateTimeKind.Utc, row.OccurredAtUtc.Kind);
        Assert.True(row.OccurredAtUtc <= now);
    }

    [Fact]
    public void Missing_values_stay_null_instead_of_empty_strings()
    {
        var row = LoginAuditLogger.Build(new LoginAuditEntry(LoginMethods.Otp, LoginOutcomes.UnknownUser, ""), null, "", Now);

        Assert.Null(row.AttemptedIdentifier);
        Assert.Null(row.IpAddress);
        Assert.Null(row.UserAgent);
        Assert.Null(row.UserId);
        Assert.Null(row.Role);
    }

    [Fact]
    public async Task A_failing_write_never_breaks_signing_in()
    {
        var logger = new LoginAuditLogger(new ThrowingScopeFactory(), new NoClient(), NullLogger<LoginAuditLogger>.Instance, new Studio.UnitTests.Security.SessionDoubles.Monitor<Studio.Application.Features.Authentication.SecurityAuditOptions>(new()));

        await logger.LogAsync(new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "admin")); // must not throw
    }

    [Fact]
    public async Task Cancellation_is_not_swallowed()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var logger = new LoginAuditLogger(new CancellingScopeFactory(cts.Token), new NoClient(), NullLogger<LoginAuditLogger>.Instance, new Studio.UnitTests.Security.SessionDoubles.Monitor<Studio.Application.Features.Authentication.SecurityAuditOptions>(new()));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => logger.LogAsync(new LoginAuditEntry(LoginMethods.Password, LoginOutcomes.Succeeded, "admin"), cts.Token));
    }

    // ---- model ----------------------------------------------------------------------------------------------------

    [Fact]
    public void Reads_are_filtered_by_the_request_tenant()
    {
        using var tenant5 = TestStudioDbContext.Create(requestTenant: 5);

        var sql = tenant5.Set<LoginAuditLog>().ToQueryString();

        Assert.Contains("CurrentTenantId", sql);
        Assert.Contains("int = 5;", sql);
    }

    [Fact]
    public void Failed_outcomes_exclude_success_and_the_steps_still_to_be_finished()
    {
        Assert.DoesNotContain(LoginOutcomes.Succeeded, LoginAuditRules.FailedOutcomes);
        Assert.DoesNotContain(LoginOutcomes.RoleSelectionRequired, LoginAuditRules.FailedOutcomes);
        // every other outcome is a failure — a newly added outcome must be classified deliberately
        var others = Enum.GetValues<LoginOutcomes>().Except(
            [LoginOutcomes.Succeeded, LoginOutcomes.RoleSelectionRequired, LoginOutcomes.SecondFactorRequired,
                LoginOutcomes.PasswordChangeRequired, LoginOutcomes.SecurityEvent]);
        Assert.Equal(others.Order(), LoginAuditRules.FailedOutcomes.Order());
    }

    // ---- report ---------------------------------------------------------------------------------------------------

    [Fact]
    public void Summary_folds_counts_fills_quiet_days_and_separates_failures()
    {
        var from = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);
        var to = new DateTime(2026, 11, 5, 0, 0, 0, DateTimeKind.Utc); // 4 days: 1..4

        var summary = GetLoginAuditSummaryQueryHandler.Build(
            from, to,
            [
                (LoginMethods.Password, LoginOutcomes.Succeeded, 5),
                (LoginMethods.Password, LoginOutcomes.WrongPassword, 3),
                (LoginMethods.Password, LoginOutcomes.RoleSelectionRequired, 2),
                (LoginMethods.Otp, LoginOutcomes.Succeeded, 4),
                (LoginMethods.Otp, LoginOutcomes.InvalidOtp, 1)
            ],
            [
                (new DateTime(2026, 11, 1), LoginOutcomes.Succeeded, 6),
                (new DateTime(2026, 11, 1), LoginOutcomes.WrongPassword, 1),
                (new DateTime(2026, 11, 3), LoginOutcomes.Succeeded, 3),
                (new DateTime(2026, 11, 3), LoginOutcomes.InvalidOtp, 3)
            ],
            uniqueUsers: 4, topIps: [], topIdentifiers: []);

        Assert.Equal(15, summary.Total);
        Assert.Equal(9, summary.Succeeded);
        Assert.Equal(4, summary.Failed);
        Assert.Equal(2, summary.RoleSelectionRequired);
        Assert.Equal(4, summary.UniqueUsers);

        Assert.Equal(["Succeeded", "WrongPassword", "RoleSelectionRequired", "InvalidOtp"], summary.ByOutcome.Select(x => x.Key));
        Assert.Equal([9, 3, 2, 1], summary.ByOutcome.Select(x => x.Count));
        Assert.Equal([("Password", 10), ("Otp", 5)], summary.ByMethod.Select(x => (x.Key, x.Count)));

        Assert.Equal(4, summary.Daily.Count);
        Assert.Equal([1, 2, 3, 4], summary.Daily.Select(x => x.Date.Day));
        Assert.Equal([(6, 1), (0, 0), (3, 3), (0, 0)], summary.Daily.Select(x => (x.Succeeded, x.Failed)));
        Assert.All(summary.Daily, d => Assert.Equal(DateTimeKind.Utc, d.Date.Kind));
    }

    [Fact]
    public void Summary_without_activity_is_all_zero_with_an_empty_day_series()
    {
        var from = new DateTime(2026, 11, 1, 0, 0, 0, DateTimeKind.Utc);

        var summary = GetLoginAuditSummaryQueryHandler.Build(from, from.AddDays(2), [], [], 0, [], []);

        Assert.Equal(0, summary.Total);
        Assert.Empty(summary.ByOutcome);
        Assert.Equal(2, summary.Daily.Count);
    }

    [Fact]
    public void Period_defaults_to_the_last_30_days_ending_now()
    {
        var (from, to) = GetLoginAuditSummaryQueryHandler.ResolvePeriod(null, null, Now);
        Assert.Equal(Now, to);
        Assert.Equal(Now.AddDays(-30), from);

        var explicitTo = new DateTimeOffset(2026, 10, 31, 0, 0, 0, TimeSpan.FromHours(3.5));
        var (f2, t2) = GetLoginAuditSummaryQueryHandler.ResolvePeriod(null, explicitTo, Now);
        Assert.Equal(explicitTo.UtcDateTime, t2);
        Assert.Equal(explicitTo.UtcDateTime.AddDays(-30), f2);
    }

    [Fact]
    public void Paging_is_clamped()
    {
        Assert.Equal((0, 100), LoginAuditRules.NormalizePaging(-3, 5000));
        Assert.Equal((2, 1), LoginAuditRules.NormalizePaging(2, 0));
    }

    // ---- validation -----------------------------------------------------------------------------------------------

    [Fact]
    public void Log_query_rejects_an_inverted_period_and_unknown_enum_values()
    {
        var validator = new GetLoginAuditLogsQueryValidator();
        var t = new DateTimeOffset(Now);

        Assert.True(validator.Validate(new GetLoginAuditLogsQuery { From = t, To = t.AddDays(1) }).IsValid);
        Assert.False(validator.Validate(new GetLoginAuditLogsQuery { From = t, To = t }).IsValid);
        Assert.False(validator.Validate(new GetLoginAuditLogsQuery { From = t, To = t.AddDays(-1) }).IsValid);
        Assert.False(validator.Validate(new GetLoginAuditLogsQuery { Outcome = (LoginOutcomes)99 }).IsValid);
        Assert.False(validator.Validate(new GetLoginAuditLogsQuery { Method = (LoginMethods)0 }).IsValid);
        Assert.True(validator.Validate(new GetLoginAuditLogsQuery()).IsValid);
    }

    [Fact]
    public void Summary_query_limits_the_period_to_a_year()
    {
        var validator = new GetLoginAuditSummaryQueryValidator();
        var t = new DateTimeOffset(Now);

        Assert.True(validator.Validate(new GetLoginAuditSummaryQuery { From = t.AddDays(-366), To = t }).IsValid);
        Assert.False(validator.Validate(new GetLoginAuditSummaryQuery { From = t.AddDays(-367), To = t }).IsValid);
        Assert.False(validator.Validate(new GetLoginAuditSummaryQuery { From = t, To = t.AddDays(-1) }).IsValid);
        Assert.True(validator.Validate(new GetLoginAuditSummaryQuery()).IsValid);
    }

    // ---- fakes ----------------------------------------------------------------------------------------------------

    private sealed class NoClient : IClientInfoAccessor
    {
        public string IpAddress => null;
        public string UserAgent => null;
    }

    private sealed class ThrowingScopeFactory : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => throw new InvalidOperationException("database is down");
    }

    private sealed class CancellingScopeFactory(CancellationToken token) : IServiceScopeFactory
    {
        public IServiceScope CreateScope() => throw new OperationCanceledException(token);
    }
}
