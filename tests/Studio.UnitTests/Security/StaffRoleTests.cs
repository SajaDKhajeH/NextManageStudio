using Studio.Application.Features.Roles;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.StaffPay;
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
    public void Every_role_is_a_team_column_unless_the_platform_admin_chose_otherwise_for_the_studio()
    {
        var seed = RoleSeed.Get();
        Assert.Equal(seed.Where(x => x.Active), seed.Where(x => x.IsTeamColumn));
        var designer = seed.Single(x => x.Id == (byte)Roles.Designer);
        var key = TenantFeatureKeys.ForTeam(designer.Name);
        Assert.True(RoleActivation.IsInTeam(designer, new Dictionary<string, bool>()));
        Assert.False(RoleActivation.IsInTeam(designer, new Dictionary<string, bool> { [key] = false }));
        designer.IsTeamColumn = false; // an added role without a column by default
        Assert.False(RoleActivation.IsInTeam(designer, new Dictionary<string, bool>()));
        Assert.True(RoleActivation.IsInTeam(designer, new Dictionary<string, bool> { [key] = true }));
        Assert.All(seed, x => Assert.True(TenantFeatureKeys.ForTeam(x.Name).Length <= 50)); // the column's length
    }

    [Fact]
    public void A_designer_or_editor_on_the_team_is_not_their_design_or_film_work()
    {
        Assert.Equal(StaffPayWork.Time, StaffPayCatalog.TeamWork(Roles.Designer));
        Assert.Equal(StaffPayWork.Time, StaffPayCatalog.TeamWork(Roles.Editor));
        Assert.Equal(StaffPayWork.Time, StaffPayCatalog.TeamWork(Roles.Photographer));
        Assert.Equal(StaffPayWork.Appointment, StaffPayCatalog.TeamWork(Roles.Reservation));
        Assert.Null(StaffPayCatalog.TeamWork(Roles.DesignSupervisor));
        Assert.Equal([Roles.Admin, Roles.Designer, Roles.Editor], Enum.GetValues<Roles>().Where(StaffPayCatalog.TeamPayIsTypedOnly));
    }

    [Fact]
    public void Every_role_that_needs_activation_can_be_switched_by_the_platform_admin()
    {
        var seed = RoleSeed.Get();
        Assert.Equal(Activated.Order(), Enum.GetValues<Roles>().Where(x => x.RequiresActivation()).Order());
        Assert.Equal(Activated.Order(), seed.Where(x => x.RequiresActivation).Select(x => (Roles)x.Id).Order());
        Assert.All(seed.Where(x => x.RequiresActivation), x =>
        {
            var key = TenantFeatureKeys.ForRole(x.Name);
            Assert.True(key.Length <= 50); // the column's length
            Assert.False(RoleActivation.IsAvailable(x, []));
            Assert.True(RoleActivation.IsAvailable(x, [key]));
        });
        Assert.DoesNotContain(TenantFeatureCatalog.All, x => x.Key.StartsWith("role.")); // they have their own window
    }

    [Theory]
    [InlineData(Roles.Secretary, true)]
    [InlineData(Roles.DesignSupervisor, false)]
    [InlineData(Roles.EditorSupervisor, false)]
    public void Public_roles_need_nothing_and_retired_ones_are_never_available(Roles role, bool available)
        => Assert.Equal(available, RoleActivation.IsAvailable(RoleSeed.Get().Single(x => x.Id == (byte)role), []));

    [Fact]
    public void An_added_role_is_a_name_with_a_team_column_and_the_simple_pay()
    {
        const Roles added = (Roles)RoleExtentions.FirstCustomId;
        Assert.True(added.IsCustom());
        Assert.DoesNotContain(Enum.GetValues<Roles>(), x => x.IsCustom());
        var card = Assert.Single(StaffPayCatalog.CardsOf(added));
        Assert.Equal((StaffPayWork.Time, StaffPayUnit.Job), (card.Work, Assert.Single(card.Units)));
        var validator = new AssignRoleCommandValidator(null!);
        Assert.True(validator.Validate(new AssignRoleCommand(1, ["custom100"])).IsValid);
        Assert.False(validator.Validate(new AssignRoleCommand(1, ["custom"])).IsValid);
        Assert.False(validator.Validate(new AssignRoleCommand(1, ["100"])).IsValid);
    }
}
