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
    [InlineData(Roles.Reservation, LoginScope.None)]
    [InlineData(Roles.Reception, LoginScope.None)]
    [InlineData(Roles.PhotoSelection, LoginScope.None)]
    [InlineData(Roles.DesignSupervisor, LoginScope.None)]
    [InlineData(Roles.EditorSupervisor, LoginScope.None)]
    [InlineData(Roles.Unknown, LoginScope.None)]
    [InlineData((Roles)200, LoginScope.None)] // a role added later opens nothing until it is decided
    public void Every_role_has_its_scope(Roles role, LoginScope scope) => Assert.Equal(scope, role.LoginScope());

    [Fact]
    public void A_full_role_hides_the_limited_ones_and_those_without_a_login()
        => Assert.Equal([Roles.Secretary, Roles.Editor], Offered(Roles.Crane, Roles.Secretary, Roles.Photographer, Roles.Editor));

    [Fact]
    public void Photographer_and_videographer_open_the_same_desk_so_there_is_nothing_to_choose()
    {
        Assert.Equal([Roles.Photographer], Offered(Roles.Videographer, Roles.Helishot, Roles.Photographer));
        // A session under the other one goes on.
        var both = new[] { Role(Roles.Photographer), Role(Roles.Videographer) };
        Assert.Equal((byte)Roles.Videographer, Assert.Single(LoginRoles.Offered(both, x => x.Id == (byte)Roles.Videographer)).Id);
        // Asking for a limited role does not get around a full one.
        Assert.Equal((byte)Roles.Secretary, Assert.Single(LoginRoles.Offered([.. both, Role(Roles.Secretary)], x => x.Id == (byte)Roles.Photographer)).Id);
    }

    [Fact]
    public void Someone_with_only_such_roles_is_not_refused_yet()
        => Assert.Equal([Roles.Crane, Roles.Helishot], Offered(Roles.Crane, Roles.Helishot));

    [Fact]
    public void A_role_added_by_the_platform_admin_never_opens_a_login()
    {
        const Roles added = (Roles)RoleExtentions.FirstCustomId;
        Assert.Empty(Offered(added));
        Assert.Equal([Roles.Secretary], Offered(added, Roles.Secretary));
        Assert.Equal([Roles.Crane], Offered(added, Roles.Crane));
    }
}
