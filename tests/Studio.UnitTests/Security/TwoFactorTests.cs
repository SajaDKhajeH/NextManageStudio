using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using OtpNet;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Application.Features.Authentication.TwoFactor;
using Studio.Application.Features.Tenants.Commands.ResetTenantUserTwoFactor;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Security;

/// <summary>AUTH 2: who is asked for a code, what a code is worth, and that no sign-in path goes around it.</summary>
public class TwoFactorTests
{
    private const string Password = "secret";

    private sealed class Clock : TimeProvider
    {
        public DateTimeOffset Now = new(2027, 1, 1, 8, 0, 0, TimeSpan.Zero);
        public override DateTimeOffset GetUtcNow() => Now;
        public void Advance(TimeSpan by) => Now += by;
    }

    private sealed class World : ITwoFactorStore, ILoginThrottleStore, ILoginAuditLogger, IPasswordHasher,
        ICurrentTenantService, ICurrentUserService
    {
        public Clock Clock { get; } = new();
        public FakeSessionStore Sessions { get; } = new();
        public List<UserTwoFactor> Rows { get; } = [];
        public List<UserRecoveryCode> Codes { get; } = [];
        public List<TrustedDevice> Devices { get; } = [];
        public Dictionary<string, int> Guesses { get; } = [];
        public List<LoginOutcomes> Outcomes { get; } = [];

        private readonly IStudioUnitOfWork _uow;
        private readonly User _user;
        private readonly TwoFactorCrypto _crypto = new(new EphemeralDataProtectionProvider());
        private readonly bool _sessionsOn;
        private readonly SessionDoubles.Monitor<TwoFactorOptions> _options;
        private readonly StaffSessionIssuer _issuer;
        private readonly TwoFactorService _twoFactor;

        public World(bool enabled = true, bool sessionsOn = true, params Roles[] roles) : this(enabled, sessionsOn, demo: false, roles)
        {
        }

        public World(bool enabled, bool sessionsOn, bool demo, params Roles[] roles)
            : this(enabled, sessionsOn, demo, mandatoryForAdmin: false, roles)
        {
        }

        public World(bool enabled, bool sessionsOn, bool demo, bool mandatoryForAdmin, params Roles[] roles)
        {
            if (roles.Length == 0)
                roles = [Roles.Designer];
            _sessionsOn = sessionsOn;
            _options = new(new TwoFactorOptions { Enabled = enabled, MandatoryForAdmin = mandatoryForAdmin });
            _issuer = SessionDoubles.Issuer(sessionsOn, Sessions, time: Clock);
            _twoFactor = new TwoFactorService(this, _crypto, this, this, _issuer, _options, Clock,
                Options.Create(new DemoOptions { Enabled = demo }));

            (_uow, _) = ScheduleNotificationDoubles.Create();
            _user = new User
            {
                Id = 10, UserName = "staff", Password = Password, Active = true,
                UserRoles = roles.Select((r, i) => new UserRole
                {
                    Id = i + 1, Active = true, RoleId = (byte)r, Role = new Role { Name = r.ToString() }
                }).ToList()
            };
            _uow.Users.Add(_user);
            Sessions.User = new SessionUser(10, "staff", "Staff Member",
                roles.Select((r, i) => new LoginUserRoleDto { Id = (byte)r, UserRoleId = i + 1, Name = r.ToString() }).ToList());
        }

        public Task<Result<LoginUserDto>> Login(bool newClient = true, string selectedRole = "", string deviceToken = null)
            => new AuthenticationQueryHandler(_uow, this, new Tokens(), this,
                    NullLogger<AuthenticationQueryHandler>.Instance,
                    new SessionDoubles.Monitor<PlatformOptions>(new PlatformOptions()), null!, null!, this,
                    Options.Create(new LoginThrottleOptions()), Clock, _issuer, _twoFactor, _options,
                    Options.Create(new PasswordChangeOptions()), Sessions)
                .Handle(new LoginQuery("staff", Password, selectedRole, TwoFactor: newClient, DeviceToken: deviceToken), default);

        private TwoFactorSignInHandler SignIn => new(_uow, Sessions, this, _twoFactor, _issuer, this, _options, Clock);

        public Task<Result<LoginUserDto>> VerifyCode(string ticket, string code, bool remember = false)
            => SignIn.Handle(new VerifyTwoFactorCommand(ticket, code, remember), default);

        public Task<Result<TwoFactorSetupDto>> SetupByTicket(string ticket)
            => SignIn.Handle(new SetupTwoFactorByTicketCommand(ticket), default);

        public Task<Result<LoginUserDto>> ConfirmByTicket(string ticket, string code)
            => SignIn.Handle(new ConfirmTwoFactorByTicketCommand(ticket, code), default);

        public Task<Result<LoginUserDto>> SelectRole(string ticket, Roles role)
            => new SelectRoleCommandHandler(_uow, Sessions, _issuer, this, Clock)
                .Handle(new SelectRoleCommand(ticket, role.ToString()), default);

        public ManageTwoFactorHandler Manage
            => new(_uow, this, Sessions, _twoFactor, this, this, new StaffManagementGuard(_uow, this), Clock, this);

        public string Code(string secret)
            => new Totp(Base32Encoding.ToBytes(secret)).ComputeTotp(Clock.Now.UtcDateTime);

        /// <summary>Gives the user a second factor and returns its secret.</summary>
        public string Enroll()
        {
            var secret = _crypto.NewSecret();
            Rows.Add(new UserTwoFactor { Id = 1, UserId = 10, Secret = _crypto.Protect(secret) });
            return secret;
        }

        public void ChangePassword(string password) => _user.Password = password;

        public Task<Result> PlatformReset(int tenantId, long userId)
        {
            _uow.Tenants.Add(new Tenant { Id = 2 });
            _user.TenantId = 2;
            return new ResetTenantUserTwoFactorCommandHandler(_uow, _twoFactor, Sessions, Clock,
                    NullLogger<ResetTenantUserTwoFactorCommandHandler>.Instance, this)
                .Handle(new ResetTenantUserTwoFactorCommand(tenantId, userId), default);
        }

        // ---------- ITwoFactorStore ----------
        public Task<UserTwoFactor> FindAsync(long userId, CancellationToken ct)
            => Task.FromResult(Rows.FirstOrDefault(x => x.UserId == userId))!;

        public void Add(UserTwoFactor twoFactor)
        {
            twoFactor.Id = Rows.Count + 1;
            Rows.Add(twoFactor);
        }

        public Task<bool> HoldsActiveRoleAsync(long userId, byte roleId, CancellationToken ct)
            => Task.FromResult(Sessions.User!.Roles.Any(x => x.Id == roleId));

        public Task<bool> TryUseTimeStepAsync(long id, long timeStep, CancellationToken ct)
        {
            var row = Rows.Single(x => x.Id == id);
            if (row.LastUsedTimeStep >= timeStep)
                return Task.FromResult(false);
            row.LastUsedTimeStep = timeStep;
            return Task.FromResult(true);
        }

        public Task<bool> TryUseRecoveryCodeAsync(long userId, string codeHash, DateTime utcNow, CancellationToken ct)
        {
            var code = Codes.FirstOrDefault(x => x.UserId == userId && x.CodeHash == codeHash && x.UsedUtc == null);
            if (code != null)
                code.UsedUtc = utcNow;
            return Task.FromResult(code != null);
        }

        public Task<int> CountRecoveryCodesAsync(long userId, CancellationToken ct)
            => Task.FromResult(Codes.Count(x => x.UserId == userId && x.UsedUtc == null));

        public Task StageReplaceRecoveryCodesAsync(long userId, IReadOnlyCollection<string> codeHashes, CancellationToken ct)
        {
            Codes.RemoveAll(x => x.UserId == userId);
            Codes.AddRange(codeHashes.Select(x => new UserRecoveryCode { UserId = userId, CodeHash = x }));
            return Task.CompletedTask;
        }

        public Task<bool> IsTrustedDeviceAsync(long userId, string tokenHash, string passwordStamp, DateTime utcNow,
            CancellationToken ct)
            => Task.FromResult(Devices.Any(x => x.UserId == userId && x.TokenHash == tokenHash
                                                && x.PasswordStamp == passwordStamp && x.ExpiresUtc > utcNow));

        public void Add(TrustedDevice device) => Devices.Add(device);

        public Task StageForgetDevicesAsync(long userId, CancellationToken ct)
        {
            Devices.RemoveAll(x => x.UserId == userId);
            return Task.CompletedTask;
        }

        public Task<bool> TryRegisterTicketAttemptAsync(long ticketId, int max, CancellationToken ct)
        {
            var ticket = Sessions.Tickets.Single(x => x.Id == ticketId);
            if (ticket.Attempts >= max)
                return Task.FromResult(false);
            ticket.Attempts++;
            return Task.FromResult(true);
        }

        public Task<bool> TryPassTicketAsync(long ticketId, CancellationToken ct)
        {
            var ticket = Sessions.Tickets.Single(x => x.Id == ticketId);
            var waiting = ticket.AwaitingSecondFactor;
            ticket.AwaitingSecondFactor = false;
            return Task.FromResult(waiting);
        }

        // ---------- the rest ----------
        public Task<LoginAttempt> RegisterAttemptAsync(int tenantId, string userNameKey, bool captchaPassed,
            LoginThrottleOptions limits, DateTime utcNow, CancellationToken ct)
        {
            var counted = Guesses.GetValueOrDefault(userNameKey);
            if (counted >= limits.BlockAfter)
                return Task.FromResult(new LoginAttempt(LoginAttemptStatus.Blocked));
            Guesses[userNameKey] = counted + 1;
            return Task.FromResult(new LoginAttempt(LoginAttemptStatus.Granted, counted + 1));
        }

        public Task ResetAsync(int tenantId, string userNameKey, CancellationToken ct)
        {
            Guesses.Remove(userNameKey);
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

        public string Hash(string password) => password;

        public PasswordVerificationOutcome Verify(string storedPassword, string providedPassword)
            => storedPassword == providedPassword ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;

        TenantContext ICurrentTenantService.CurrentTenant => new() { TenantId = 1, Domain = "https://studio.test" };

        long ICurrentUserService.UserId => 10;
        long ICurrentUserService.UserRoleId => 1;
        Roles ICurrentUserService.Role => (Roles)Sessions.User!.Roles[0].Id;
        Task<string> ICurrentUserService.GetFullNameAsync(CancellationToken ct) => Task.FromResult("Staff Member");
        bool ICurrentUserService.IsStaffTeam => false;

        private sealed class Tokens : ITokenIssuer
        {
            public string IssueToken(LoginUserDto user, LoginUserRoleDto role) => "legacy-token";
            public string IssueSessionToken(LoginUserDto user, LoginUserRoleDto role, Guid sid, DateTime expiresUtc) => "token";
        }
    }

    private static void AssertNothingIssued(World world, Result<LoginUserDto> result)
    {
        Assert.Null(result.Data?.Token);
        Assert.Null(result.Data?.RefreshToken);
        Assert.Empty(world.Sessions.Sessions);
    }

    [Theory]
    [InlineData("", new[] { Roles.Designer })]
    [InlineData("", new[] { Roles.Designer, Roles.Editor })]
    [InlineData("Designer", new[] { Roles.Designer, Roles.Editor })] // the password-repeating path of older pages
    public async Task A_right_password_alone_issues_nothing_to_an_enrolled_user(string selectedRole, Roles[] roles)
    {
        var world = new World(roles: roles);
        world.Enroll();

        var result = await world.Login(selectedRole: selectedRole);

        Assert.True(result.Data.TwoFactorRequired);
        Assert.NotNull(result.Data.LoginTicket);
        AssertNothingIssued(world, result);
        AssertNothingIssued(world, await world.SelectRole(result.Data.LoginTicket, Roles.Designer));
        Assert.Equal([LoginOutcomes.SecondFactorRequired], world.Outcomes);
    }

    [Fact]
    public async Task A_page_without_the_code_step_is_told_to_reload_instead_of_getting_a_tokenless_success()
    {
        var world = new World();
        world.Enroll();

        var result = await world.Login(newClient: false);

        Assert.False(result.Success);
        AssertNothingIssued(world, result);
        Assert.Empty(world.Sessions.Tickets);
    }

    [Theory]
    [InlineData(false, true)] // switched off
    [InlineData(true, false)] // no sessions: the feature is off as well
    public async Task While_off_sign_in_is_as_before(bool enabled, bool sessionsOn)
    {
        var world = new World(enabled, sessionsOn, Roles.Admin);
        world.Enroll();

        var result = await world.Login(newClient: false);

        Assert.True(result.Success);
        Assert.NotNull(result.Data.Token);
        Assert.False(result.Data.TwoFactorRequired);
        Assert.Null(result.Data.TwoFactorGraceDaysLeft);
    }

    [Fact]
    public async Task The_code_opens_the_session_and_works_only_once()
    {
        var world = new World();
        var code = world.Code(world.Enroll());

        var first = (await world.Login()).Data.LoginTicket;
        var signedIn = await world.VerifyCode(first, code);

        Assert.True(signedIn.Success, signedIn.Message);
        Assert.NotNull(signedIn.Data.RefreshToken);
        Assert.False((await world.VerifyCode(first, code)).Success); // the ticket is used up

        var second = (await world.Login()).Data.LoginTicket;
        Assert.False((await world.VerifyCode(second, code)).Success); // replay
        Assert.Single(world.Sessions.Sessions);
    }

    [Fact]
    public async Task Persian_digits_are_accepted_and_a_multi_role_user_then_chooses()
    {
        var world = new World(roles: [Roles.Designer, Roles.Editor]);
        var code = world.Code(world.Enroll());
        var persian = new string(code.Select(c => (char)('۰' + (c - '0'))).ToArray());

        var ticket = (await world.Login()).Data.LoginTicket;
        var verified = await world.VerifyCode(ticket, persian);

        Assert.True(verified.Success, verified.Message);
        Assert.Equal(2, verified.Data.Roles.Count);
        AssertNothingIssued(world, verified);
        Assert.NotNull((await world.SelectRole(verified.Data.LoginTicket, Roles.Editor)).Data.Token);
    }

    [Fact]
    public async Task One_sign_in_allows_five_codes()
    {
        var world = new World();
        var secret = world.Enroll();
        var ticket = (await world.Login()).Data.LoginTicket;

        for (var i = 0; i < 5; i++)
            Assert.False((await world.VerifyCode(ticket, "not-a-code")).Success);

        AssertNothingIssued(world, await world.VerifyCode(ticket, world.Code(secret)));
    }

    [Fact]
    public async Task Signing_in_again_does_not_buy_unlimited_codes()
    {
        var world = new World();
        var secret = world.Enroll();
        for (var signIn = 0; signIn < 2; signIn++)
        {
            var ticket = (await world.Login()).Data.LoginTicket;
            for (var i = 0; i < 5; i++)
                await world.VerifyCode(ticket, "not-a-code");
        }

        // The tenth wrong code is the one that paused the account.
        Assert.Equal(SecurityEvents.AccountPaused, Assert.Single(world.Events).Event);

        var third = (await world.Login()).Data.LoginTicket;
        var refused = await world.VerifyCode(third, world.Code(secret));

        Assert.Equal(TwoFactorService.BlockedMessage, refused.Message);
        AssertNothingIssued(world, refused);
    }

    /// <summary>The demo's visitors share the Admin account: nobody is ever made to set up (or asked for) a code there.</summary>
    [Fact]
    public async Task The_demo_never_asks_an_admin_for_two_factor_nor_lets_anyone_set_it_up()
    {
        var world = new World(enabled: true, sessionsOn: true, demo: true, mandatoryForAdmin: true, Roles.Admin);
        var first = await world.Login();
        Assert.NotNull(first.Data.Token);
        Assert.Null(first.Data.TwoFactorGraceDaysLeft);

        world.Clock.Advance(TimeSpan.FromDays(30));
        world.Sessions.Sessions.Clear();
        var late = await world.Login(selectedRole: "Admin");
        Assert.NotNull(late.Data.Token);
        Assert.False(late.Data.TwoFactorRequired);

        Assert.False((await world.Manage.Handle(new SetupTwoFactorCommand(Password), default)).Success);
    }

    [Fact]
    public async Task By_default_an_admin_is_never_reminded_nor_made_to_set_it_up()
    {
        Assert.False(new TwoFactorOptions().MandatoryForAdmin);
        var world = new World(roles: Roles.Admin);
        // Left from when it was mandatory: the grace period is long over.
        world.Rows.Add(new UserTwoFactor { Id = 1, UserId = 10, GraceStartedUtc = world.Clock.Now.UtcDateTime.AddDays(-60) });

        var result = await world.Login();
        var status = await world.Manage.Handle(new GetTwoFactorStatusQuery(), default);

        Assert.NotNull(result.Data.Token);
        Assert.False(result.Data.TwoFactorRequired);
        Assert.Null(result.Data.TwoFactorGraceDaysLeft);
        Assert.True(status.Data.Available);
        Assert.False(status.Data.Mandatory);
        Assert.Null(status.Data.GraceDaysLeft);
        Assert.True((await world.Manage.Handle(new SetupTwoFactorCommand(Password), default)).Success);
    }

    [Fact]
    public async Task Where_mandatory_an_admin_has_fourteen_days_and_then_must_set_it_up_to_get_in()
    {
        var world = new World(enabled: true, sessionsOn: true, demo: false, mandatoryForAdmin: true, Roles.Admin);
        var first = await world.Login();
        Assert.NotNull(first.Data.Token);
        Assert.Equal(14, first.Data.TwoFactorGraceDaysLeft);

        world.Clock.Advance(TimeSpan.FromDays(14));
        world.Sessions.Sessions.Clear();
        var late = await world.Login(selectedRole: "Admin");

        Assert.True(late.Data.TwoFactorRequired);
        Assert.True(late.Data.TwoFactorSetupRequired);
        AssertNothingIssued(world, late);
        Assert.False((await world.VerifyCode(late.Data.LoginTicket, "123456")).Success);

        var setup = await world.SetupByTicket(late.Data.LoginTicket);
        var done = await world.ConfirmByTicket(late.Data.LoginTicket, world.Code(setup.Data.SecretKey));

        Assert.True(done.Success, done.Message);
        Assert.NotNull(done.Data.RefreshToken);
        Assert.Equal(TwoFactorService.RecoveryCodeCount, done.Data.RecoveryCodes.Count);
        Assert.StartsWith("data:image/png;base64,", setup.Data.QrImage);
        Assert.Contains("otpauth://totp/Studio%20studio.test:staff", setup.Data.SetupUri);
        Assert.Contains(world.Sessions.RevokedAll, x => x.Reason == SessionRevokeReasons.TwoFactorChanged);
    }

    [Fact]
    public async Task An_enrolled_secret_cannot_be_replaced_with_only_the_password()
    {
        var world = new World(roles: Roles.Admin);
        world.Enroll();
        var secret = world.Rows.Single().Secret;
        var ticket = (await world.Login()).Data.LoginTicket;

        Assert.False((await world.SetupByTicket(ticket)).Success);
        Assert.Equal(secret, world.Rows.Single().Secret);
        Assert.Null(world.Rows.Single().PendingSecret);
    }

    [Fact]
    public async Task A_backup_code_works_once_however_it_is_typed()
    {
        var world = new World(roles: Roles.Admin);
        var secret = world.Enroll();
        var codes = await world.Manage.Handle(new RegenerateRecoveryCodesCommand(Password, world.Code(secret)), default);
        var typed = codes.Data[0].ToLowerInvariant().Replace("-", " ");

        var first = (await world.Login()).Data.LoginTicket;
        Assert.True((await world.VerifyCode(first, typed)).Success);
        var second = (await world.Login()).Data.LoginTicket;
        Assert.False((await world.VerifyCode(second, codes.Data[0])).Success);
    }

    [Fact]
    public async Task A_remembered_device_skips_the_code_until_the_password_changes_or_thirty_days_pass()
    {
        var world = new World();
        var code = world.Code(world.Enroll());
        var ticket = (await world.Login()).Data.LoginTicket;
        var device = (await world.VerifyCode(ticket, code, remember: true)).Data.DeviceToken;

        Assert.NotNull((await world.Login(deviceToken: device)).Data.Token);
        Assert.True((await world.Login(deviceToken: "someone-else")).Data.TwoFactorRequired);

        world.Clock.Advance(TimeSpan.FromDays(30));
        Assert.True((await world.Login(deviceToken: device)).Data.TwoFactorRequired);
        world.Clock.Advance(TimeSpan.FromDays(-30));

        world.ChangePassword("secret"); // same stored value: still trusted
        Assert.NotNull((await world.Login(deviceToken: device)).Data.Token);
        world.Devices.Single().PasswordStamp = SessionSecrets.Hash("an older password hash");
        Assert.True((await world.Login(deviceToken: device)).Data.TwoFactorRequired);
    }

    [Fact]
    public async Task Setting_up_from_the_account_needs_the_password_and_moving_phones_needs_a_code()
    {
        var world = new World();

        Assert.False((await world.Manage.Handle(new SetupTwoFactorCommand("wrong"), default)).Success);
        var setup = await world.Manage.Handle(new SetupTwoFactorCommand(Password), default);
        var codes = await world.Manage.Handle(new ConfirmTwoFactorCommand(world.Code(setup.Data.SecretKey)), default);

        Assert.True(codes.Success, codes.Message);
        Assert.False((await world.Manage.Handle(new SetupTwoFactorCommand(Password), default)).Success);
        Assert.True((await world.Manage.Handle(new SetupTwoFactorCommand(Password, codes.Data[0]), default)).Success);
        Assert.Equal(SecurityEvents.TwoFactorEnabled, Assert.Single(world.Events).Event);
    }

    [Theory]
    [InlineData(Roles.Admin, true, false)]
    [InlineData(Roles.Admin, false, true)]
    [InlineData(Roles.Designer, true, true)]
    public async Task Only_those_for_whom_it_is_optional_can_turn_it_off(Roles role, bool mandatoryForAdmin, bool allowed)
    {
        var world = new World(enabled: true, sessionsOn: true, demo: false, mandatoryForAdmin, role);
        var secret = world.Enroll();

        var result = await world.Manage.Handle(new DisableTwoFactorCommand(Password, world.Code(secret)), default);

        Assert.Equal(allowed, result.Success);
        Assert.Equal(allowed, world.Rows.Single().Secret == null);
        Assert.Equal(allowed, world.Events.Any(x => x.Event == SecurityEvents.TwoFactorDisabled));
    }

    [Theory]
    [InlineData(2, 10, true)]
    [InlineData(2, 99, false)] // not a user of that tenant
    [InlineData(9, 10, false)] // unknown tenant
    public async Task The_platform_reset_turns_off_only_the_named_user_of_the_named_tenant(int tenantId, long userId, bool done)
    {
        var world = new World(roles: Roles.Admin);
        world.Enroll();

        var result = await world.PlatformReset(tenantId, userId);

        Assert.Equal(done, result.Success);
        Assert.Equal(done, world.Rows.Single().Secret == null);
        Assert.Equal(done, world.Sessions.RevokedAll.Count == 1);
        Assert.Equal(done, world.Events.Any(x =>
            x.Event == SecurityEvents.TwoFactorResetByPlatform && x.TenantId == tenantId && x.ActorUserId == null));
    }

    [Fact]
    public async Task A_non_admin_cannot_reset_someone_else()
    {
        var world = new World();

        var result = await world.Manage.Handle(new ResetUserTwoFactorCommand(11), default);

        Assert.False(result.Success);
    }
}
