using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Users.Commands.UpdateUser;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Commands.ChangePassword;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Security;

/// <summary>SEC-A08: rules for a new password, and the current-password check of the self-service change.</summary>
public class PasswordPolicyTests
{
    [Theory]
    [InlineData("k7#mQ2pz", true)]
    [InlineData("a long passphrase", true)]   // no character-mix rule
    [InlineData("k7#mQ2p", false)]            // too short
    [InlineData("        ", false)]
    [InlineData("12345678", false)]
    [InlineData("۱۲۳۴۵۶۷۸", false)]
    [InlineData("PassWord", false)]
    [InlineData("zzzzzzzz", false)]
    [InlineData("Mahdiye1", false)]           // equals the user name
    public void New_password_rules(string password, bool accepted)
        => Assert.Equal(accepted, PasswordPolicy.Check(password, "mahdiye1") == null);

    [Theory]
    [InlineData(false, null, "n3w-secret", true)]      // old frontend during the rollout
    [InlineData(false, "wrong", "n3w-secret", false)]  // a value that is sent is always verified
    [InlineData(true, null, "n3w-secret", false)]
    [InlineData(true, "wrong", "n3w-secret", false)]
    [InlineData(true, "old-secret", "n3w-secret", true)]
    [InlineData(true, "old-secret", "12345678", false)]
    public async Task Change_password(bool required, string current, string next, bool changed)
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        var user = new User { Id = 10, UserName = "staff", Active = true, Password = "hash:old-secret" };
        uow.Users.Add(user);
        var sessions = new FakeSessionStore();
        var handler = new ChangePasswordCommandHandler(uow, new CurrentUser(), new Hasher(),
            Options.Create(new PasswordChangeOptions { RequireCurrentPassword = required }), sessions, TimeProvider.System, new RecordingAudit(),
            Options.Create(new DemoOptions()));

        var result = await handler.Handle(new ChangePasswordCommand(next, current), default);

        Assert.Equal(changed, result.Success);
        Assert.Equal(changed ? "hash:" + next : "hash:old-secret", user.Password);
        Assert.Equal(changed ? 1 : 0, state.Saves);
        Assert.Equal(changed ? 1 : 0, sessions.RevokedAll.Count);
    }

    /// <summary>The demo's visitors share its accounts: one of them must not lock the others out.</summary>
    [Fact]
    public async Task The_demo_refuses_a_password_change()
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        var user = new User { Id = 10, UserName = "staff", Active = true, Password = "hash:old-secret" };
        uow.Users.Add(user);
        var sessions = new FakeSessionStore();
        var handler = new ChangePasswordCommandHandler(uow, new CurrentUser(), new Hasher(),
            Options.Create(new PasswordChangeOptions { RequireCurrentPassword = true }), sessions, TimeProvider.System, new RecordingAudit(),
            Options.Create(new DemoOptions { Enabled = true }));

        var result = await handler.Handle(new ChangePasswordCommand("n3w-secret", "old-secret"), default);

        Assert.False(result.Success);
        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.Equal(DemoOptions.RefusedMessage, result.Message);
        Assert.Equal("hash:old-secret", user.Password);
        Assert.Equal(0, state.Saves);
        Assert.Empty(sessions.RevokedAll);
    }

    /// <summary>Not someone else's either (Personnel.aspx); without a password the edit goes on as usual.</summary>
    [Fact]
    public async Task The_demo_refuses_a_password_through_user_update()
    {
        var handler = new UpdateUserCommandHandler(null!, new Hasher(), new AllowAll(), new CurrentUser(),
            Options.Create(new PasswordChangeOptions()), new FakeSessionStore(), TimeProvider.System, new RecordingAudit(),
            Options.Create(new DemoOptions { Enabled = true }));

        var result = await handler.Handle(new UpdateUserCommand(11, "a", "b", true, default, "", "", "other",
            "n3w-secret", null, "", ""), default);

        Assert.False(result.Success);
        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.Equal(DemoOptions.RefusedMessage, result.Message);
    }

    /// <summary><c>User/Update</c> must not be a way around the current-password check.</summary>
    [Fact]
    public async Task Own_password_cannot_be_set_through_user_update_once_required()
    {
        var handler = new UpdateUserCommandHandler(null!, new Hasher(), new AllowAll(), new CurrentUser(),
            Options.Create(new PasswordChangeOptions { RequireCurrentPassword = true }), new FakeSessionStore(), TimeProvider.System, new RecordingAudit(),
            Options.Create(new DemoOptions()));

        var result = await handler.Handle(new UpdateUserCommand(10, "a", "b", true, default, "", "", "staff",
            "n3w-secret", null, "", ""), default);

        Assert.False(result.Success);
    }

    private sealed class AllowAll : IStaffManagementGuard
    {
        public Task<Result> CanManageUserAsync(long userId, bool allowSelf, CancellationToken ct) => Task.FromResult(Result.Ok());
        public Task<Result> CanAssignRolesAsync(long userId, IReadOnlyCollection<Roles> roles, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result> CanRemoveUserAsync(long userId, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result> CanSetPagesAsync(long userRoleId, IReadOnlyCollection<short> pages, CancellationToken ct) => throw new NotSupportedException();
        public Task<Result> CanSetDataPermissionsAsync(long userRoleId, DataPermissionCategories category,
            IReadOnlyCollection<(long? ExistingId, long RowId, decimal? DiscountPercent)> rows, CancellationToken ct) => throw new NotSupportedException();
    }

    private sealed class Hasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;
        public PasswordVerificationOutcome Verify(string storedHash, string providedPassword)
            => storedHash == Hash(providedPassword) ? PasswordVerificationOutcome.Success : PasswordVerificationOutcome.Failed;
    }

    private sealed class CurrentUser : ICurrentUserService
    {
        public long UserId => 10;
        public long UserRoleId => 1;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("staff");
    }
}
