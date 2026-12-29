using Studio.Application.Common;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Security;

/// <summary>SEC-A03: staff-management hierarchy ("junior staff only").</summary>
public class StaffManagementRulesTests
{
    private const long Me = 10, Other = 20;
    private static readonly Roles[] Junior = [Roles.Designer];

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Nobody_may_act_on_their_own_account(bool actorIsAdmin)
    {
        var result = StaffManagementRules.CheckManageUser(actorIsAdmin, Me, Me, Junior, allowSelf: false);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact]
    public void Own_profile_may_be_edited_when_allowed()
        => Assert.True(StaffManagementRules.CheckManageUser(false, Me, Me, [Roles.Secretary], allowSelf: true).Success);

    [Theory]
    [InlineData(Roles.Admin)]
    [InlineData(Roles.Secretary)]
    public void Secretary_cannot_manage_admins_or_secretaries(Roles targetRole)
    {
        var result = StaffManagementRules.CheckManageUser(false, Me, Other, [Roles.Designer, targetRole], allowSelf: true);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact]
    public void Secretary_can_manage_junior_staff()
        => Assert.True(StaffManagementRules.CheckManageUser(false, Me, Other, [Roles.Designer, Roles.Editor], allowSelf: false).Success);

    [Fact]
    public void Admin_can_manage_anyone_else()
        => Assert.True(StaffManagementRules.CheckManageUser(true, Me, Other, [Roles.Admin, Roles.Secretary], allowSelf: false).Success);

    [Theory]
    [InlineData(Roles.Admin)]
    [InlineData(Roles.Secretary)]
    public void Only_admin_grants_admin_or_secretary(Roles role)
    {
        Assert.Equal(ErrorType.Forbidden, StaffManagementRules.CheckGrantRoles(false, [Roles.Designer, role]).ErrorType);
        Assert.True(StaffManagementRules.CheckGrantRoles(true, [role]).Success);
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(false, true, true)]
    [InlineData(false, false, false)]
    public void Role_change_needs_admin_or_the_personnel_page(bool admin, bool page, bool allowed)
        => Assert.Equal(allowed, StaffManagementRules.CheckRoleChangePermission(admin, page).Success);

    [Fact]
    public void Secretary_grants_junior_roles()
        => Assert.True(StaffManagementRules.CheckGrantRoles(false, [Roles.Designer, Roles.Photographer, Roles.Editor]).Success);

    [Theory]
    [InlineData(true, false, 0, false)]  // demote / remove the only active admin → blocked
    [InlineData(true, false, 1, true)]   // another admin remains
    [InlineData(true, true, 0, true)]    // stays admin
    [InlineData(false, false, 0, true)]  // not an admin
    public void The_last_active_admin_is_kept(bool isAdmin, bool remainsAdmin, int otherAdmins, bool allowed)
    {
        var result = StaffManagementRules.CheckKeepsAnAdmin(isAdmin, remainsAdmin, otherAdmins);

        Assert.Equal(allowed, result.Success);
        if (!allowed) Assert.Equal(ErrorType.Conflict, result.ErrorType);
    }

    [Fact]
    public void Secretary_adds_only_pages_she_has_but_may_keep_existing_ones()
    {
        var mine = new HashSet<short> { 1, 2 };
        var targets = new HashSet<short> { 7 };

        Assert.True(StaffManagementRules.CheckNewPages(false, mine, targets, [1, 2, 7]).Success);   // 7 already granted by an admin
        Assert.True(StaffManagementRules.CheckNewPages(false, mine, targets, [1]).Success);         // removing is fine
        Assert.Equal(ErrorType.Forbidden, StaffManagementRules.CheckNewPages(false, mine, targets, [1, 9]).ErrorType);
        Assert.True(StaffManagementRules.CheckNewPages(true, new HashSet<short>(), targets, [9]).Success); // admin: any page
    }

    [Theory]
    [InlineData(false, 10.0, 0.0, 10.0, true)]    // up to her own discount
    [InlineData(false, 10.0, 0.0, 11.0, false)]   // above her own
    [InlineData(false, null, 0.0, 5.0, false)]    // no own row = 0%
    [InlineData(false, 0.0, 30.0, 30.0, true)]    // unchanged value an admin set
    [InlineData(false, 0.0, 30.0, 20.0, true)]    // lowering it
    [InlineData(false, 5.0, 30.0, 40.0, false)]   // raising it above both
    [InlineData(true, null, 0.0, 100.0, true)]    // admin
    public void Secretary_raises_a_discount_at_most_to_her_own(bool admin, double? own, double? current, double? requested, bool allowed)
    {
        var result = StaffManagementRules.CheckDiscount(admin, (decimal?)own, (decimal?)current, (decimal?)requested);

        Assert.Equal(allowed, result.Success);
        if (!allowed) Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Theory]
    [InlineData("Admin", true)]
    [InlineData("Designer", true)]
    [InlineData("Unknown", false)]
    [InlineData("1", false)]        // numeric strings parse as enum values — rejected
    [InlineData("SuperUser", false)]
    [InlineData("admin", false)]    // exact names only
    public void Assign_role_validator_accepts_only_defined_role_names(string role, bool valid)
    {
        var validator = new AssignRoleCommandValidator(localizer: null!);

        Assert.Equal(valid, validator.Validate(new AssignRoleCommand(1, [role])).IsValid);
    }
}
