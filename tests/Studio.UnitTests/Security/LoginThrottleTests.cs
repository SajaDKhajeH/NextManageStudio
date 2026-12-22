using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Common;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Security;

/// <summary>
/// AUTH 0-3: how the staff login uses the attempt counter. The counter itself is atomic SQL and is tested in
/// <c>Integration/LoginThrottleStoreIntegrationTests</c>.
/// </summary>
public class LoginThrottleTests
{
    [Theory]
    [InlineData("staff")]
    [InlineData("nobody")]
    public async Task A_refused_attempt_never_checks_the_password_and_looks_the_same_for_unknown_names(string name)
    {
        var world = new World { Status = LoginAttemptStatus.CaptchaRequired };

        var result = await world.Login(name, "secret");

        Assert.False(result.Success);
        Assert.True(result.Data.CaptchaRequired);
        Assert.Equal((0, 0), (world.Verifications, world.Resets));
        Assert.Equal(LoginOutcomes.Throttled, world.Outcomes.Single());
        world.Status = LoginAttemptStatus.Granted;
        Assert.Equal((await world.Login(name, "wrong")).Message, result.Message);
    }

    [Theory]
    [InlineData(4, false)]
    [InlineData(5, true)]
    public async Task A_wrong_password_announces_the_captcha_from_the_fifth_attempt(int attempts, bool required)
    {
        var world = new World { Attempts = attempts };

        var result = await world.Login("staff", "wrong");

        Assert.Equal(required, result.Data?.CaptchaRequired ?? false);
        Assert.Equal(0, world.Resets);
    }

    /// <summary>The attempt that uses up the limit pauses the account, unless the password was right.</summary>
    [Theory]
    [InlineData("staff", "wrong", 9, false)]
    [InlineData("staff", "wrong", 10, true)]
    [InlineData("staff", "secret", 10, false)]
    [InlineData("nobody", "wrong", 10, false)]
    public async Task The_pause_of_an_account_is_recorded_once(string name, string password, int attempts, bool recorded)
    {
        var world = new World { Attempts = attempts };

        await world.Login(name, password);

        Assert.Equal(recorded, world.Events.Any(x => x.Event == SecurityEvents.AccountPaused && x.UserId == 10));
    }

    [Fact]
    public async Task The_right_password_forgets_the_attempts_and_the_account_is_counted_under_its_stored_name()
    {
        var world = new World();

        var result = await world.Login("  STAFF‌ ", "secret");

        // The in-memory user lookup is exact, so the typed variant is "unknown" here; it still shares the key.
        Assert.False(result.Success);
        Assert.True((await world.Login("staff", "secret")).Success);
        Assert.Equal(["STAFF", "STAFF"], world.Keys);
        Assert.Equal(1, world.Resets);
    }

    [Theory]
    [InlineData("123456", true)]
    [InlineData("۱۲۳۴۵۶", true)]
    [InlineData("000000", false)]
    [InlineData(null, false)]
    public async Task The_captcha_answer_is_passed_to_the_counter(string code, bool passed)
    {
        var world = new World();

        await world.Login("staff", "secret", captchaId: code == null ? null : 7, code);

        Assert.Equal(passed, world.CaptchaPassed);
    }

    /// <summary>A platform name that never asked for a captcha would reveal itself.</summary>
    [Fact]
    public async Task A_platform_account_is_counted_and_refused_like_any_other_name()
    {
        var world = new World { Attempts = 5 };

        var wrong = await world.Login("owner", "wrong");
        world.Status = LoginAttemptStatus.CaptchaRequired;
        var refused = await world.Login("owner", "platform-secret");

        Assert.True(wrong.Data.CaptchaRequired);
        Assert.True(refused.Data.CaptchaRequired);
        Assert.False(refused.Success);
        Assert.Equal(wrong.Message, refused.Message);
        Assert.Equal(1, world.Verifications); // the refused attempt never checked the password
        Assert.Equal(["OWNER", "OWNER"], world.Keys);
        Assert.Empty(world.Outcomes);        // never in the studio's audit

        world.Status = LoginAttemptStatus.Granted;
        Assert.True((await world.Login("owner", "platform-secret")).Success);
        Assert.Equal(1, world.Resets);
    }

    [Fact]
    public async Task While_not_enforced_nothing_is_counted()
    {
        var world = new World { Enforce = false, Status = LoginAttemptStatus.Blocked };

        var result = await world.Login("staff", "secret");

        Assert.True(result.Success);
        Assert.Empty(world.Keys);
        Assert.Equal(0, world.Resets);
    }

    private sealed class World : ILoginThrottleStore, ICaptchaStore, IPasswordHasher, ILoginAuditLogger, ITokenIssuer,
        ICurrentTenantService, IOptionsMonitor<PlatformOptions>
    {
        private readonly IStudioUnitOfWork _uow;

        public World()
        {
            (_uow, _) = ScheduleNotificationDoubles.Create();
            _uow.Users.Add(new User
            {
                Id = 10, UserName = "staff", Password = "secret", Active = true,
                UserRoles = [new UserRole { Id = 1, Active = true, RoleId = (byte)Roles.Admin, Role = new Role() }]
            });
        }

        public bool Enforce { get; init; } = true;
        public LoginAttemptStatus Status { get; set; }
        public int Attempts { get; init; } = 1;
        public bool CaptchaPassed { get; private set; }
        public int Verifications { get; private set; }
        public int Resets { get; private set; }
        public List<string> Keys { get; } = [];
        public List<LoginOutcomes> Outcomes { get; } = [];

        public Task<Result<LoginUserDto>> Login(
            string name, string password, long? captchaId = null, string code = null)
            => new AuthenticationQueryHandler(_uow, this, this, this, NullLogger<AuthenticationQueryHandler>.Instance, this,
                    this, this, this, Options.Create(new LoginThrottleOptions { Enforce = Enforce }), TimeProvider.System,
                    SessionDoubles.Issuer(), SessionDoubles.TwoFactorOff(), null!,
                    Options.Create(new PasswordChangeOptions()), null!)
                .Handle(new LoginQuery(name, password, "", captchaId, code), default);

        public Task<LoginAttempt> RegisterAttemptAsync(int tenantId, string userNameKey, bool captchaPassed,
            LoginThrottleOptions limits, DateTime utcNow, CancellationToken ct)
        {
            Keys.Add(userNameKey);
            CaptchaPassed = captchaPassed;
            return Task.FromResult(new LoginAttempt(Status, Attempts));
        }

        public Task ResetAsync(int tenantId, string userNameKey, CancellationToken ct)
        {
            Resets++;
            return Task.CompletedTask;
        }

        public Task<bool> TryConsumeAsync(long captchaId, string code, int tenantId, DateTime now, CancellationToken ct)
            => Task.FromResult(code == "123456");

        public string Hash(string password) => password;
        public PasswordVerificationOutcome Verify(string storedHash, string providedPassword)
        {
            Verifications++;
            return storedHash == providedPassword ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;
        }

        public List<SecurityAuditEntry> Events { get; } = [];

        public Task LogEventAsync(SecurityAuditEntry entry)
        {
            Events.Add(entry);
            return Task.CompletedTask;
        }

        public Task LogAsync(LoginAuditEntry entry, CancellationToken ct)
        {
            Outcomes.Add(entry.Outcome);
            return Task.CompletedTask;
        }

        public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => "token";
        public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc)
            => throw new NotSupportedException();
        public TenantContext CurrentTenant => new() { TenantId = 1 };
        public PlatformOptions CurrentValue { get; } =
            new() { Admins = { new() { UserName = "owner", PasswordHash = "platform-secret" } } };
        public PlatformOptions Get(string name) => CurrentValue;
        public IDisposable OnChange(Action<PlatformOptions, string> listener) => null;
    }
}
