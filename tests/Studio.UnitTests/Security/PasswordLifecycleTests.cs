using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Commands.ResetPasswordByOTP;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Authentication.TwoFactor;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Security;

/// <summary>AUTH 3: recovery takes the new password, and a password someone else chose is replaced at sign-in.</summary>
public class PasswordLifecycleTests
{
    private const string Old = "issued-by-admin";
    private const string New = "my-own-secret";
    private const string UserName = "staff-member";
    private const string Mobile = "09120000000";
    private const int Code = 123456;

    [Fact]
    public async Task While_off_a_marked_password_signs_in_and_a_new_one_is_ignored()
    {
        var world = new World { Lifecycle = false };

        var result = await world.Login(newClient: false, newPassword: New);

        Assert.Equal("session-token", result.Data.Token);
        Assert.Equal((Old, true), (world.User.Password, world.User.MustChangePassword));
    }

    [Fact]
    public async Task A_page_without_the_new_step_is_told_to_reload()
    {
        var world = new World();

        var result = await world.Login(newClient: false);

        Assert.False(result.Success);
        Assert.Null(result.Data);
        Assert.Empty(world.Sessions.Sessions);
    }

    [Fact]
    public async Task A_marked_password_gets_no_token_until_it_is_replaced()
    {
        var world = new World();

        var asked = await world.Login();

        Assert.True(asked.Success);
        Assert.True(asked.Data.PasswordChangeRequired);
        Assert.Null(asked.Data.Token);
        Assert.Null(asked.Data.LoginTicket);
        Assert.Empty(world.Sessions.Sessions);
        Assert.Equal([LoginOutcomes.PasswordChangeRequired], world.Outcomes);

        var done = await world.Login(newPassword: New);

        Assert.Equal("session-token", done.Data.Token);
        Assert.Equal((New, false), (world.User.Password, world.User.MustChangePassword));
        Assert.Equal(SessionRevokeReasons.PasswordChanged, Assert.Single(world.Sessions.RevokedAll).Reason);
    }

    [Theory]
    [InlineData(Old)]        // the same password
    [InlineData(UserName)]
    [InlineData("12345678")]
    [InlineData("short")]
    public async Task A_refused_new_password_changes_nothing(string candidate)
    {
        var world = new World();

        var result = await world.Login(newPassword: candidate);

        Assert.False(result.Success);
        Assert.Equal((Old, true), (world.User.Password, world.User.MustChangePassword));
        Assert.Empty(world.Sessions.Sessions);
    }

    [Fact]
    public async Task A_wrong_password_does_not_reveal_the_mark_or_change_anything()
    {
        var world = new World();

        var result = await world.Login(password: "guess", newPassword: New);

        Assert.Equal(ErrorType.Unauthorized, result.ErrorType);
        Assert.Null(result.Data);
        Assert.Equal(Old, world.User.Password);
    }

    [Fact]
    public async Task The_second_factor_is_still_asked_after_the_change()
    {
        var world = new World { TwoFactor = true };

        var result = await world.Login(newPassword: New);

        Assert.True(result.Data.TwoFactorRequired);
        Assert.Null(result.Data.Token);
        Assert.Empty(world.Sessions.Sessions);
        Assert.Equal(New, world.User.Password);
    }

    [Fact]
    public async Task While_off_recovery_sends_a_temporary_password_that_has_to_be_replaced_later()
    {
        var world = new World { Lifecycle = false };
        world.User.MustChangePassword = false;

        var result = await world.Recover(New);

        Assert.True(result.Success, result.Message);
        Assert.NotEqual(New, world.User.Password);
        Assert.Contains(world.User.Password, Assert.Single(world.Texts));
        Assert.True(world.User.MustChangePassword);
    }

    [Fact]
    public async Task Recovery_saves_the_chosen_password_and_sends_nothing()
    {
        var world = new World();

        var result = await world.Recover(New);

        Assert.True(result.Success, result.Message);
        Assert.Equal((New, false), (world.User.Password, world.User.MustChangePassword));
        Assert.Empty(world.Texts);
        Assert.Equal(1, world.Consumed);
        Assert.Equal(1, world.Resets); // a paused name may sign in again
        Assert.Equal(Studio.Domain.Enums.SecurityEvents.PasswordResetBySms, Assert.Single(world.Events).Event);
        Assert.Equal(SessionRevokeReasons.PasswordChanged, Assert.Single(world.Sessions.RevokedAll).Reason);
    }

    [Theory]
    [InlineData(null)] // a page without the password step
    [InlineData("12345678")]
    public async Task Recovery_does_not_touch_the_code_for_a_request_it_cannot_use(string candidate)
    {
        var world = new World();

        var result = await world.Recover(candidate);

        Assert.False(result.Success);
        Assert.Equal((0, 0), (world.Attempts, world.Consumed));
        Assert.Equal(Old, world.User.Password);
    }

    [Fact]
    public async Task A_password_equal_to_the_user_name_keeps_the_code_usable()
    {
        var world = new World();

        var refused = await world.Recover(UserName);

        Assert.False(refused.Success);
        Assert.Equal(0, world.Consumed);
        Assert.True((await world.Recover(New)).Success);
    }

    [Fact]
    public async Task A_wrong_code_changes_nothing()
    {
        var world = new World();

        var result = await world.Recover(New, code: 654321);

        Assert.False(result.Success);
        Assert.Equal(Old, world.User.Password);
        Assert.Equal(0, world.Consumed);
    }

    private sealed class World : IPasswordHasher, ILoginThrottleStore, ILoginAuditLogger, IOtpChallengeStore,
        ICurrentTenantService, ITokenIssuer, ISmsSender
    {
        private readonly IStudioUnitOfWork _uow;

        public World()
        {
            (_uow, _) = ScheduleNotificationDoubles.Create();
            User = new User
            {
                Id = 10, TenantId = 1, UserName = UserName, Password = Old, Mobile = Mobile, Active = true,
                MustChangePassword = true,
                UserRoles = [new UserRole { Id = 1, Active = true, RoleId = (byte)Roles.Designer, Role = new Role() }]
            };
            _uow.Users.Add(User);
            Sessions.User = new SessionUser(10, UserName, "Staff Member",
                [new LoginUserRoleDto { Id = (byte)Roles.Designer, UserRoleId = 1, Name = "Designer" }]);

            var otp = Notification.ForOTP(1, Mobile, "code", 10, Code);
            otp.SetSuccess("id", 0);
            _uow.Notifications.Add(otp);
        }

        public User User { get; }
        public FakeSessionStore Sessions { get; } = new();
        public bool Lifecycle { get; init; } = true;
        public bool TwoFactor { get; init; }
        public List<LoginOutcomes> Outcomes { get; } = [];
        public List<string> Texts { get; } = [];
        public int Attempts { get; private set; }
        public int Consumed { get; private set; }
        public int Resets { get; private set; }

        private IOptions<PasswordChangeOptions> Passwords
            => Options.Create(new PasswordChangeOptions { LifecycleEnabled = Lifecycle });

        public Task<Result<LoginUserDto>> Login(bool newClient = true, string password = Old, string newPassword = null)
        {
            var issuer = SessionDoubles.Issuer(enabled: true, Sessions, this);
            var second = new TwoFactorService(new EnrolledStore(), new TwoFactorCrypto(new EphemeralDataProtectionProvider()),
                this, this, issuer, new SessionDoubles.Monitor<TwoFactorOptions>(new TwoFactorOptions { Enabled = TwoFactor }),
                TimeProvider.System, Options.Create(new DemoOptions()));
            return new AuthenticationQueryHandler(_uow, this, this, this, NullLogger<AuthenticationQueryHandler>.Instance,
                    new SessionDoubles.Monitor<PlatformOptions>(new PlatformOptions()), null!, null!, this,
                    Options.Create(new LoginThrottleOptions()), TimeProvider.System, issuer, second,
                    new SessionDoubles.Monitor<TwoFactorOptions>(new TwoFactorOptions()), Passwords, Sessions)
                .Handle(new LoginQuery(UserName, password, "", TwoFactor: newClient, PasswordChange: newClient,
                    NewPassword: newPassword), default);
        }

        public Task<Result> Recover(string newPassword, int code = Code)
            => new ResetPasswordByOTPCommandHandler(this, _uow, this, this, this,
                    Options.Create(new OtpDeliveryOptions()), NullLogger<ResetPasswordByOTPCommandHandler>.Instance,
                    Sessions, TimeProvider.System, Passwords, this, this, Options.Create(new DemoOptions()))
                .Handle(new ResetPasswordByOTPCommand(Mobile, code.ToString(), newPassword), default);

        public string Hash(string password) => password;
        public PasswordVerificationOutcome Verify(string storedHash, string providedPassword)
            => storedHash == providedPassword ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;

        public Task<bool> TryRegisterAttemptAsync(int tenantId, long notificationId, int maxAttempts, CancellationToken ct)
            => Task.FromResult(++Attempts <= maxAttempts);

        public Task<bool> TryConsumeAsync(int tenantId, long notificationId, long consumedById, DateTime consumedAt,
            CancellationToken ct)
            => Task.FromResult(++Consumed == 1);

        public Task<LoginAttempt> RegisterAttemptAsync(int tenantId, string userNameKey, bool captchaPassed,
            LoginThrottleOptions limits, DateTime utcNow, CancellationToken ct)
            => Task.FromResult(new LoginAttempt(LoginAttemptStatus.Granted, 1));

        public Task ResetAsync(int tenantId, string userNameKey, CancellationToken ct)
        {
            Resets++;
            return Task.CompletedTask;
        }

        public List<SecurityAuditEntry> Events { get; } = [];

        public Task LogEventAsync(SecurityAuditEntry entry)
        {
            Events.Add(entry);
            return Task.CompletedTask;
        }

        public Task LogAsync(LoginAuditEntry entry, CancellationToken ct = default)
        {
            Outcomes.Add(entry.Outcome);
            return Task.CompletedTask;
        }

        public TenantContext CurrentTenant => new() { TenantId = 1, TenantName = "studio", Domain = "https://studio.test" };

        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => "token";
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc)
            => "session-token";

        public Task<Result<SendSmsResult>> SendSmsAsync(int tenantId, string receiver, string text, CancellationToken ct)
            => throw new NotSupportedException();

        public Task<Result<SendSmsResult>> SendSmsOTPAsync(int tenantId, string receiver, string text, CancellationToken ct)
        {
            // The test hasher stores passwords as they are, so the text can be matched against the stored value.
            Texts.Add(text);
            return Task.FromResult(Result<SendSmsResult>.Ok(new SendSmsResult { MessageId = "fake" }));
        }
    }

    /// <summary>Every user has a second factor; only the calls made before the code step are answered.</summary>
    private sealed class EnrolledStore : ITwoFactorStore
    {
        public Task<UserTwoFactor> FindAsync(long userId, CancellationToken ct)
            => Task.FromResult(new UserTwoFactor { Id = 1, UserId = userId, Secret = "secret" });

        public void Add(UserTwoFactor twoFactor) => throw new NotSupportedException();
        public Task<bool> HoldsActiveRoleAsync(long userId, byte roleId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> TryUseTimeStepAsync(long id, long timeStep, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> TryUseRecoveryCodeAsync(long userId, string codeHash, DateTime utcNow, CancellationToken ct)
            => throw new NotSupportedException();
        public Task<int> CountRecoveryCodesAsync(long userId, CancellationToken ct) => throw new NotSupportedException();
        public Task StageReplaceRecoveryCodesAsync(long userId, IReadOnlyCollection<string> codeHashes, CancellationToken ct)
            => throw new NotSupportedException();
        public Task<bool> IsTrustedDeviceAsync(long userId, string tokenHash, string passwordStamp, DateTime utcNow,
            CancellationToken ct) => Task.FromResult(false);
        public void Add(TrustedDevice device) => throw new NotSupportedException();
        public Task StageForgetDevicesAsync(long userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<bool> TryRegisterTicketAttemptAsync(long ticketId, int max, CancellationToken ct)
            => throw new NotSupportedException();
        public Task<bool> TryPassTicketAsync(long ticketId, CancellationToken ct) => throw new NotSupportedException();
    }
}
