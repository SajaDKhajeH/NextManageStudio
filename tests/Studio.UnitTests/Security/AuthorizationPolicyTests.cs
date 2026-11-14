using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Studio.Api.Authorization;
using Studio.Shared.Constants;
using System.Security.Claims;

namespace Studio.UnitTests.Security;

/// <summary>SEC-01: staff-only default/fallback policies; customer tokens and anonymous callers are kept out.</summary>
public class AuthorizationPolicyTests
{
    private static readonly ServiceProvider Services = new ServiceCollection()
        .AddLogging()
        .AddAuthorization(StudioPolicies.Configure)
        .BuildServiceProvider();

    private static ClaimsPrincipal Anonymous() => new(new ClaimsIdentity());

    private static ClaimsPrincipal User(string role, string userRoleId) => new(new ClaimsIdentity(
        [
            new Claim(StudioClaimTypes.UserId, "42"),
            new Claim(ClaimTypes.Role, role),
            new Claim(StudioClaimTypes.UserRoleId, userRoleId)
        ], authenticationType: "Test"));

    private static ClaimsPrincipal Customer() => User("Customer", "0");

    private static async Task<bool> Allowed(ClaimsPrincipal user, AuthorizationPolicy policy)
        => (await Services.GetRequiredService<IAuthorizationService>().AuthorizeAsync(user, policy)).Succeeded;

    private static async Task<AuthorizationPolicy> Policy(string name)
        => (await Services.GetRequiredService<IAuthorizationPolicyProvider>().GetPolicyAsync(name))!;

    private static async Task<AuthorizationPolicy> Fallback()
        => (await Services.GetRequiredService<IAuthorizationPolicyProvider>().GetFallbackPolicyAsync())!;

    private static async Task<AuthorizationPolicy> Default()
        => await Services.GetRequiredService<IAuthorizationPolicyProvider>().GetDefaultPolicyAsync();

    [Theory]
    [InlineData("Admin", "5")]
    [InlineData("Secretary", "7")]
    [InlineData("Designer", "9")]
    [InlineData("Photographer", "11")]
    public async Task Fallback_and_default_admit_staff(string role, string userRoleId)
    {
        Assert.True(await Allowed(User(role, userRoleId), await Fallback()));
        Assert.True(await Allowed(User(role, userRoleId), await Default()));
    }

    [Fact]
    public async Task Fallback_and_default_reject_anonymous_and_customers()
    {
        foreach (var policy in new[] { await Fallback(), await Default(), await Policy(StudioPolicies.Staff) })
        {
            Assert.False(await Allowed(Anonymous(), policy));
            Assert.False(await Allowed(Customer(), policy));
        }
    }

    [Theory]
    [InlineData("Admin", "0")]      // staff role with the customer user-role id
    [InlineData("Customer", "5")]   // customer role with a staff user-role id
    public async Task Inconsistent_tokens_are_neither_staff_nor_customer(string role, string userRoleId)
    {
        Assert.False(await Allowed(User(role, userRoleId), await Fallback()));
        Assert.False(await Allowed(User(role, userRoleId), await Policy(StudioPolicies.Customer)));
    }

    [Fact]
    public async Task Token_without_role_or_user_role_is_not_staff()
    {
        var bare = new ClaimsPrincipal(new ClaimsIdentity([new Claim(StudioClaimTypes.UserId, "1")], "Test"));
        Assert.False(await Allowed(bare, await Fallback()));
    }

    [Fact]
    public async Task Customer_policy_admits_only_customers()
    {
        var policy = await Policy(StudioPolicies.Customer);
        Assert.True(await Allowed(Customer(), policy));
        Assert.False(await Allowed(User("Admin", "5"), policy));
        Assert.False(await Allowed(Anonymous(), policy));
    }

    [Fact]
    public async Task StaffOrCustomer_admits_both_but_not_anonymous()
    {
        var policy = await Policy(StudioPolicies.StaffOrCustomer);
        Assert.True(await Allowed(Customer(), policy));
        Assert.True(await Allowed(User("Secretary", "7"), policy));
        Assert.False(await Allowed(Anonymous(), policy));
    }

    [Fact]
    public async Task Admin_policy_requires_the_admin_role()
    {
        var policy = await Policy(StudioPolicies.Admin);
        Assert.True(await Allowed(User("Admin", "5"), policy));
        Assert.False(await Allowed(User("Secretary", "7"), policy));
        Assert.False(await Allowed(Customer(), policy));
    }
}
