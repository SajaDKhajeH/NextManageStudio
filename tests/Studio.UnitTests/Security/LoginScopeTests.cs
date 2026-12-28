using Studio.Application.Common;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;

namespace Studio.UnitTests.Security;

/// <summary>Which roles open a login, and which of a person's roles are offered at sign-in.</summary>
public class LoginScopeTests
{
    private static LoginUserRoleDto Role(Roles role) => new() { Id = (byte)role, UserRoleId = (byte)role, Name = role.ToString() };

    private static Roles[] Offered(params Roles[] active)
        => LoginRoles.Offered(active.Select(Role).ToList()).Select(x => (Roles)x.Id).ToArray();

    [Theory]
    [InlineData(Roles.Admin, LoginScope.Full)]
    [InlineData(Roles.Secretary, LoginScope.Full)]
    [InlineData(Roles.Designer, LoginScope.Full)]
    [InlineData(Roles.Editor, LoginScope.Full)]
    [InlineData(Roles.Photographer, LoginScope.Limited)]
    [InlineData(Roles.Videographer, LoginScope.Limited)]
    [InlineData(Roles.Helishot, LoginScope.None)]
    [InlineData(Roles.Crane, LoginScope.None)]
    [InlineData(Roles.PhotographerInHospital, LoginScope.None)]
    [InlineData(Roles.Unknown, LoginScope.None)]
    [InlineData((Roles)200, LoginScope.None)] // a role added later opens nothing until it is decided
    public void Every_role_has_its_scope(Roles role, LoginScope scope) => Assert.Equal(scope, role.LoginScope());

    [Fact]
    public void Roles_without_a_login_are_not_offered_next_to_one_that_has_it()
        => Assert.Equal([Roles.Secretary, Roles.Photographer], Offered(Roles.Crane, Roles.Secretary, Roles.Photographer, Roles.Helishot));

    [Fact]
    public void Someone_with_only_such_roles_is_not_refused_yet()
        => Assert.Equal([Roles.Crane, Roles.Helishot], Offered(Roles.Crane, Roles.Helishot));
}
