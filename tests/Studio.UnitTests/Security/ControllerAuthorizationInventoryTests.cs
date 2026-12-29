using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Studio.Api.Authorization;
using Studio.Api.Controllers.Public;
using System.Reflection;

namespace Studio.UnitTests.Security;

/// <summary>
/// SEC-01 regression guard: every action is staff-only (fallback/default policy) unless it is on one of the two
/// allow-lists below. Adding an anonymous or customer endpoint must be a deliberate change to these lists.
/// </summary>
public class ControllerAuthorizationInventoryTests
{
    private static readonly string[] ExpectedAnonymous =
    [
        "Authentication.GenerateCaptcha",
        "Authentication.Login",
        "Authentication.ResetPasswordByOTP",
        "Authentication.SelectRole", // the single-use login ticket is the credential
        "Authentication.VerifyTwoFactor", // the login ticket (password already proven) and a code
        "Authentication.SetupTwoFactorByTicket", // the login ticket; only while the user has no second factor
        "Authentication.ConfirmTwoFactorByTicket",
        "Authentication.SendCustomerOTP",
        "Authentication.SendResetPasswordOTP",
        "Authentication.ValidateCaptcha",
        "Authentication.VerifyOTP",
        "HealthCheck.Check",
        "Session.ExchangeImpersonation", // the single-use code a platform admin created
        "Session.Logout", // the refresh token is the credential (the access token may have expired)
        "Session.Options", // says only whether sign-in creates sessions
        "Session.Refresh",
        "SurveyPublic.Get",
        "SurveyPublic.Submit",
        "Invoice.GetForPrint",
        "PaymentGateway.Create",
        "PaymentGateway.Result",
        "ProjectRules.Create",
        "ReleaseNote.Export", // stage → production sync, guarded by the shared sync key
        "Setting.Enamad",
        "Setting.StudioName",
        "ShortUrl.Click",
        "SiteBooking.Hold",
        "SiteBooking.ReleaseHold",
        "SiteBooking.Submit",
        "SitePayment.PaymentResult",
        "SitePayment.Start",
        "SiteStatus.Get",
        "SiteCatalog.Bootstrap",
        "SiteCatalog.Brand",
        "SiteCatalog.Calendar",
        "SiteCatalog.Halls",
        "SiteCatalog.Media",
        "SiteCatalog.Slots",
        "SiteOtp.Captcha",
        "SiteOtp.Send",
        "SiteOtp.Verify",
        "Tenant.GetTenantInfoForReport",
    ];

    private static readonly string[] ExpectedCustomerReachable =
    [
        "CustomerPanel.Logout",
        "CustomerPanel.Overview",
        "CustomerPanel.Photo",
        "CustomerPanel.PhotoDecisions",
        "CustomerPanel.Photos",
        "PaymentGateway.CreateCustomerPayment",
        "Setting.IsToman",
    ];

    private static readonly string[] CustomerPolicies = [StudioPolicies.Customer, StudioPolicies.StaffOrCustomer];

    private sealed record Action(string Name, Type Controller, IReadOnlyList<object> Attributes);

    private static IEnumerable<Action> Actions() =>
        typeof(StudioPolicies).Assembly.GetTypes()
            .Where(t => t is { IsClass: true, IsAbstract: false } && typeof(ControllerBase).IsAssignableFrom(t))
            .SelectMany(controller => controller
                .GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(m => !m.IsSpecialName && m.GetCustomAttribute<NonActionAttribute>() is null)
                .Select(m => new Action(
                    $"{controller.Name.Replace("Controller", "")}.{m.Name}",
                    controller,
                    controller.GetCustomAttributes(inherit: true).Concat(m.GetCustomAttributes(inherit: true)).ToList())));

    private static bool IsPublicApi(Action a) => typeof(PublicBaseController).IsAssignableFrom(a.Controller);

    private static bool IsAnonymous(Action a) => a.Attributes.OfType<IAllowAnonymous>().Any();

    /// <summary>
    /// Customer-reachable only if EVERY authorize attribute (class + action) admits a customer: policies are ANDed,
    /// and a bare [Authorize] means the staff-only default policy.
    /// </summary>
    private static bool IsCustomerReachable(Action a)
    {
        var data = a.Attributes.OfType<IAuthorizeData>().ToList();
        return data.Count > 0 && data.All(d =>
            CustomerPolicies.Contains(d.Policy)
            || (d.Roles?.Split(',').Select(r => r.Trim()).Contains("Customer") ?? false));
    }

    [Fact]
    public void Every_action_is_classified_once_for_support_sessions()
    {
        var actions = Actions().Where(a => !IsPublicApi(a)).Select(a => a.Name).Distinct().Order().ToList();
        var listed = ImpersonationAccess.Read.Concat(ImpersonationAccess.Write).Concat(ImpersonationAccess.Blocked)
            .Order().ToList();

        Assert.Equal(actions, listed); // a new action must be added to exactly one set
    }

    [Theory]
    [InlineData("Authentication.ChangePassword")]
    [InlineData("Session.SwitchRole")] // would hand out a session without the support claim
    [InlineData("Session.Refresh")]
    [InlineData("TwoFactor.Disable")]
    [InlineData("Tenant.ExportData")]
    [InlineData("User.Create")]
    [InlineData("Role.Assign")]
    [InlineData("Permission.CreatePermission")]
    [InlineData("PaymentGateway.Create")]
    public void Support_sessions_never_reach_credentials_exports_or_gateways(string action)
        => Assert.False(ImpersonationAccess.IsAllowed(action, allowWrite: true));

    [Fact]
    public void Changes_need_the_write_mode()
    {
        Assert.False(ImpersonationAccess.IsAllowed("Schedule.Create", allowWrite: false));
        Assert.True(ImpersonationAccess.IsAllowed("Schedule.Create", allowWrite: true));
        Assert.True(ImpersonationAccess.IsAllowed("Schedule.GetAllSchedules", allowWrite: false));
        Assert.False(ImpersonationAccess.IsAllowed("Unknown.Action", allowWrite: true));
        // One name for reading and saving: only the GET is open in read mode.
        Assert.True(ImpersonationAccess.IsAllowed("Setting.WorkingHours", allowWrite: false, isGet: true));
        Assert.False(ImpersonationAccess.IsAllowed("Setting.WorkingHours", allowWrite: false));
    }

    [Fact]
    public void Only_allow_listed_actions_are_anonymous()
    {
        var anonymous = Actions().Where(a => !IsPublicApi(a) && IsAnonymous(a)).Select(a => a.Name).Distinct().Order();
        Assert.Equal(ExpectedAnonymous.Order(), anonymous);
    }

    [Fact]
    public void Only_allow_listed_actions_are_reachable_by_customer_tokens()
    {
        var customer = Actions().Where(a => !IsAnonymous(a) && IsCustomerReachable(a)).Select(a => a.Name).Distinct().Order();
        Assert.Equal(ExpectedCustomerReachable.Order(), customer);
    }

    [Fact]
    public void Customer_actions_are_not_combined_with_a_staff_only_attribute()
    {
        // A class-level bare [Authorize] (or a staff role list) ANDed with the Customer policy locks customers out.
        var broken = Actions()
            .Where(a => a.Attributes.OfType<IAuthorizeData>().Any(d => CustomerPolicies.Contains(d.Policy)))
            .Where(a => !IsCustomerReachable(a))
            .Select(a => a.Name)
            .ToList();
        Assert.Empty(broken);
    }

    [Fact]
    public void Public_api_controllers_stay_on_the_api_key_rate_limited_base()
    {
        var publicActions = Actions().Where(IsPublicApi).ToList();
        Assert.NotEmpty(publicActions);
        Assert.All(publicActions, a => Assert.True(IsAnonymous(a), a.Name));
    }
}
