using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tenants.Commands.SetTenantUserPassword;
using Studio.Domain.Entities;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Security;

public class TenantUserPasswordTests
{
    private sealed class Hasher : IPasswordHasher
    {
        public string Hash(string password) => "hash:" + password;
        public PasswordVerificationOutcome Verify(string storedHash, string providedPassword) => throw new NotSupportedException();
    }

    private static async Task<(Result Result, User User, int Saves)> Set(int tenantId, long userId, string userName = "staff")
    {
        var (uow, state) = ScheduleNotificationDoubles.Create();
        uow.Tenants.Add(new Tenant { Id = 1 });
        uow.Tenants.Add(new Tenant { Id = 2 });
        var user = new User { Id = 10, TenantId = 2, UserName = userName, Password = "old" };
        uow.Users.Add(user);
        var handler = new SetTenantUserPasswordCommandHandler(uow, new Hasher(),
            NullLogger<SetTenantUserPasswordCommandHandler>.Instance, new FakeSessionStore(), TimeProvider.System, new RecordingAudit());

        var result = await handler.Handle(new SetTenantUserPasswordCommand(tenantId, userId, "new-secret"), default);

        return (result, user, state.Saves);
    }

    [Fact]
    public async Task The_new_password_is_stored_hashed()
    {
        var (result, user, saves) = await Set(2, 10);

        Assert.True(result.Success);
        Assert.Equal(("hash:new-secret", 1), (user.Password, saves));
        Assert.True(user.MustChangePassword); // chosen by someone else
    }

    [Theory]
    [InlineData(1, 10, "staff", ErrorType.NotFound)]  // a user of another tenant
    [InlineData(2, 99, "staff", ErrorType.NotFound)]
    [InlineData(9, 10, "staff", ErrorType.NotFound)]  // unknown tenant
    [InlineData(2, 10, "", ErrorType.Validation)]     // cannot sign in at all
    public async Task Nothing_changes_when_the_request_is_refused(int tenantId, long userId, string userName, ErrorType expected)
    {
        var (result, user, saves) = await Set(tenantId, userId, userName);

        Assert.Equal(expected, result.ErrorType);
        Assert.Equal(("old", 0), (user.Password, saves));
    }

    [Theory]
    [InlineData("k7#mQ2pz", true)]
    [InlineData("k7#mQ2p", false)]
    [InlineData("        ", false)]
    public void Password_length_is_checked(string password, bool valid)
        => Assert.Equal(valid, new SetTenantUserPasswordCommandValidator()
            .Validate(new SetTenantUserPasswordCommand(2, 10, password)).IsValid);
}
