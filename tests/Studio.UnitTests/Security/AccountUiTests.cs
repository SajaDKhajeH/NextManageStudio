using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Security;

using Roles = Studio.Domain.Enums.Roles;

public class AccountUiTests
{
    private sealed class CurrentUser : ICurrentUserService
    {
        public long UserId => 10;
        public long UserRoleId => 1;
        public Roles Role => Roles.Designer;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("Staff Member");
    }

    private static AccountQueriesHandler Handler(bool ui, bool sessions = true)
    {
        var store = new FakeSessionStore
        {
            User = new SessionUser(10, "staff", "Staff Member",
                [new LoginUserRoleDto { Name = "Designer", Title = "طراح" }, new LoginUserRoleDto { Name = "Editor", Title = "تدوینگر" }])
        };
        return new(null!, store, SessionDoubles.Issuer(sessions, store), new CurrentUser(),
            Options.Create(new AccountUiOptions { Enabled = ui }));
    }

    [Fact]
    public async Task The_caller_gets_their_own_roles()
    {
        var result = await Handler(ui: true).Handle(new GetMyRolesQuery(), default);

        Assert.True(result.Success);
        Assert.Equal(["Designer", "Editor"], result.Data.Select(x => x.Name));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)] // no sessions, no role switch
    public async Task Nothing_is_listed_while_switched_off(bool ui, bool sessions)
        => Assert.False((await Handler(ui, sessions).Handle(new GetMyRolesQuery(), default)).Success);

    [Fact]
    public async Task Recent_sign_ins_are_refused_while_switched_off()
        => Assert.False((await Handler(ui: false).Handle(new GetMyRecentSignInsQuery(), default)).Success);

    [Fact]
    public void Recent_sign_ins_are_only_the_callers_finished_password_attempts_newest_first()
    {
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        long id = 0;
        LoginAuditLog Row(long user, LoginOutcomes outcome, LoginMethods method = LoginMethods.Password) => new()
        {
            Id = ++id, UserId = user, Outcome = outcome, Method = method, OccurredAtUtc = start.AddMinutes(id)
        };
        var log = new List<LoginAuditLog>
        {
            Row(10, LoginOutcomes.Succeeded),                   // 1
            Row(11, LoginOutcomes.Succeeded),                   // someone else
            Row(10, LoginOutcomes.WrongPassword),               // 3
            Row(10, LoginOutcomes.RoleSelectionRequired),       // a step, not a sign-in
            Row(10, LoginOutcomes.SecondFactorRequired),        // a step, not a sign-in
            Row(10, LoginOutcomes.Succeeded, LoginMethods.Otp)  // the same person as a customer
        };

        Assert.Equal([3L, 1L], AccountQueriesHandler.Own(log.AsQueryable(), 10).Select(x => x.Id));

        for (var i = 0; i < 20; i++) log.Add(Row(10, LoginOutcomes.Succeeded));
        Assert.Equal(AccountQueriesHandler.RecentCount, AccountQueriesHandler.Own(log.AsQueryable(), 10).Count());
    }
}
