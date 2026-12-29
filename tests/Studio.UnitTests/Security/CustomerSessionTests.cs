using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Commands.VerifyOTP;
using Studio.Application.Features.Authentication.CustomerSessions;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Security;

/// <summary>Customer sign-in: the code opens a server-side session and signing out ends it.</summary>
public class CustomerSessionTests
{
    private sealed class Store : ICustomerSessionStore
    {
        public List<CustomerSession> Sessions { get; } = [];
        public Task StartAsync(CustomerSession session, CancellationToken ct) { Sessions.Add(session); return Task.CompletedTask; }
        public Task<bool> IsValidAsync(long personId, Guid sid, DateTime utcNow, CancellationToken ct)
            => Task.FromResult(Sessions.Any(x => x.PersonId == personId && x.Sid == sid && x.RevokedUtc == null && x.ExpiresUtc > utcNow));
        public Task RevokeAsync(long personId, Guid sid, DateTime utcNow, CancellationToken ct)
        {
            foreach (var x in Sessions.Where(x => x.PersonId == personId && x.Sid == sid)) x.RevokedUtc = utcNow;
            return Task.CompletedTask;
        }
    }

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class Otp : IOtpChallengeStore
    {
        public Task<bool> TryRegisterAttemptAsync(int tenantId, long notificationId, int maxAttempts, CancellationToken ct) => Task.FromResult(true);
        public Task<bool> TryConsumeAsync(int tenantId, long notificationId, long consumedById, DateTime consumedAt, CancellationToken ct) => Task.FromResult(true);
    }

    private sealed class Tokens : ITokenIssuer
    {
        public (Guid Sid, DateTime Expires) Issued { get; private set; }
        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => throw new InvalidOperationException("a customer token needs a session");
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc)
        {
            Issued = (sid, expiresUtc);
            return "token";
        }
    }

    private sealed class Audit : ILoginAuditLogger
    {
        public Task LogEventAsync(SecurityAuditEntry entry) => Task.CompletedTask;
        public Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Customer(long personId, Guid sid) : ICurrentUserService
    {
        public long UserId => personId;
        public long UserRoleId => 0;
        public Guid? SessionId => sid;
        public Roles Role => default;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("");
    }

    private static async Task<(Store Store, Tokens Tokens, Clock Clock, bool Success, LoginUserDto Data)> SignInAsync(int code)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        uow.Families.Add(new Family { Id = 50, TenantId = 1, FatherId = 51, Father = new Person { Id = 51, FirstName = "علی", LastName = "احمدی", Mobile = "09121234567" } });
        var sms = Notification.ForOTP(1, "09121234567", "", 51, 123456);
        sms.SentTime = DateTime.Now;
        uow.Notifications.Add(sms);
        var (store, tokens, clock) = (new Store(), new Tokens(), new Clock());
        var result = await new VerifyOTPCommandHandler(uow, new Otp(), tokens, new Audit(), store,
                new SessionDoubles.Monitor<CustomerSessionOptions>(new CustomerSessionOptions { Minutes = 45 }), clock)
            .Handle(new VerifyOTPCommand("09121234567", code), default);
        return (store, tokens, clock, result.Success, result.Data);
    }

    [Fact]
    public async Task The_right_code_opens_a_session_that_logout_ends()
    {
        var (store, tokens, clock, success, data) = await SignInAsync(123456);

        Assert.True(success);
        Assert.Equal(("token", 45 * 60), (data.Token, data.ExpiresInSeconds));
        var session = Assert.Single(store.Sessions);
        Assert.Equal((51L, "09121234567", tokens.Issued.Sid, tokens.Issued.Expires), (session.PersonId, session.Mobile, session.Sid, session.ExpiresUtc));

        Task<bool> Valid(long person, Guid sid) => new ValidateCustomerSessionQueryHandler(store, clock).Handle(new(person, sid), default);
        Assert.True(await Valid(51, session.Sid));
        Assert.False(await Valid(52, session.Sid));
        Assert.False(await Valid(51, Guid.Empty));

        await new CustomerLogoutCommandHandler(store, new Customer(51, session.Sid), clock).Handle(new CustomerLogoutCommand(), default);
        Assert.False(await Valid(51, session.Sid));
    }

    [Fact]
    public async Task The_session_ends_by_itself()
    {
        var (store, _, clock, _, _) = await SignInAsync(123456);
        clock.Now += TimeSpan.FromMinutes(46);
        Assert.False(await new ValidateCustomerSessionQueryHandler(store, clock).Handle(new(51, store.Sessions[0].Sid), default));
    }

    [Fact]
    public async Task A_wrong_code_opens_nothing()
    {
        var (store, _, _, success, _) = await SignInAsync(111111);
        Assert.False(success);
        Assert.Empty(store.Sessions);
    }
}
