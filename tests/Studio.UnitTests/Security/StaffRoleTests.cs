using Studio.Application.Features.Roles;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;
using Studio.Infrastructure.Persistence.Seed;
using Studio.Shared.Constants;

namespace Studio.UnitTests.Security;

/// <summary>The role catalog: numbers, team columns and which roles a studio needs activated.</summary>
public class StaffRoleTests
{
    private static readonly Roles[] Activated =
        [Roles.PhotographerInHospital, Roles.Helishot, Roles.Crane, Roles.Reservation, Roles.Reception, Roles.PhotoSelection];

    [Fact]
    public void The_seed_has_every_role_and_keeps_the_retired_ones_inactive()
    {
        var seed = RoleSeed.Get();
        Assert.Equal(seed.Length, seed.Select(x => x.Id).Distinct().Count());
        Assert.Equal(Enum.GetValues<Roles>().Where(x => x != Roles.Unknown && !x.IsRetired()).Order(),
            seed.Where(x => x.Active).Select(x => (Roles)x.Id).Order());
        Assert.All(seed.Where(x => x.Active), x => Assert.Equal(((Roles)x.Id).ToString(), x.Name));
        Assert.Equal([2, 9], seed.Where(x => !x.Active).Select(x => (int)x.Id).Order());
        Assert.False(new AssignRoleCommandValidator(null!).Validate(new AssignRoleCommand(1, [nameof(Roles.DesignSupervisor)])).IsValid);
    }

    [Fact]
    public void Team_columns_are_the_roles_that_work_on_a_project_time()
        => Assert.Equal([Roles.Photographer, Roles.Secretary, Roles.Videographer, Roles.Helishot, Roles.Crane,
                Roles.Reservation, Roles.Reception, Roles.PhotoSelection],
            RoleSeed.Get().Where(x => x.IsTeamColumn).Select(x => (Roles)x.Id).Order());

    [Fact]
    public void Every_role_that_needs_activation_can_be_switched_by_the_platform_admin()
    {
        Assert.Equal(Activated.Order(), Enum.GetValues<Roles>().Where(x => x.RequiresActivation()).Order());
        Assert.All(Activated, x =>
        {
            var key = TenantFeatureKeys.ForRole(x.ToString());
            Assert.True(TenantFeatureCatalog.Contains(key));
            Assert.True(key.Length <= 50); // the column's length
            Assert.False(RoleActivation.IsAvailable(x, []));
            Assert.True(RoleActivation.IsAvailable(x, [key]));
        });
    }

    [Theory]
    [InlineData(Roles.Secretary, true)]
    [InlineData(Roles.Unknown, false)]
    [InlineData(Roles.DesignSupervisor, false)]
    [InlineData(Roles.EditorSupervisor, false)]
    public void Public_roles_need_nothing_and_retired_ones_are_never_available(Roles role, bool available)
        => Assert.Equal(available, RoleActivation.IsAvailable(role, []));
}
