using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Api.Authorization;
using Studio.Api.Filter;
using Studio.Domain.Enums;
using System.Reflection;
using System.Security.Claims;

namespace Studio.UnitTests.Security;

/// <summary>A photographer or videographer reaches their desk and their own account, and nothing else.</summary>
public class LimitedAccessTests
{
    /// <summary>Adding an action here is a decision about what photographers see; nothing joins by itself.</summary>
    private static readonly string[] Expected =
    [
        "Authentication.ChangePassword",
        "MyDesk.CompleteFollowup", "MyDesk.Followup", "MyDesk.Followups", "MyDesk.Week",
        "Session.EndImpersonation", "Session.List", "Session.RecentSignIns", "Session.Revoke", "Session.RevokeAll", "Session.Roles", "Session.SwitchRole",
        "TwoFactor.Confirm", "TwoFactor.Disable", "TwoFactor.RegenerateRecoveryCodes", "TwoFactor.Setup", "TwoFactor.Status"
    ];

    private static readonly List<(string Name, bool Anonymous)> Actions = typeof(LimitedAccess).Assembly.GetTypes()
        .Where(x => !x.IsAbstract && typeof(ControllerBase).IsAssignableFrom(x))
        .SelectMany(c => c.GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.DeclaringType!.Assembly == typeof(LimitedAccess).Assembly && !m.IsSpecialName
                        && m.GetCustomAttribute<NonActionAttribute>(true) == null)
            .Select(m => ($"{c.Name[..^"Controller".Length]}.{m.Name}",
                (m.GetCustomAttributes(true).Concat(c.GetCustomAttributes(true))).OfType<IAllowAnonymous>().Any())))
        .Distinct().ToList();

    private static int? StatusFor(Roles role, string action, bool anonymous)
    {
        var parts = action.Split('.');
        var http = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.Role, role.ToString())], "test"))
        };
        var context = new AuthorizationFilterContext(new ActionContext(http, new RouteData(), new ControllerActionDescriptor
        {
            ControllerName = parts[0], ActionName = parts[1], EndpointMetadata = anonymous ? [new AllowAnonymousAttribute()] : []
        }), []);
        new LimitedAccessFilter(NullLogger<LimitedAccessFilter>.Instance).OnAuthorization(context);
        return (context.Result as ObjectResult)?.StatusCode;
    }

    [Fact]
    public void The_list_is_exactly_this_and_every_name_exists()
    {
        Assert.Equal(Expected.Order(StringComparer.Ordinal), LimitedAccess.Allowed.Order(StringComparer.Ordinal));
        Assert.Empty(Expected.Except(Actions.Select(x => x.Name)));
        Assert.True(Actions.Count > 300, $"only {Actions.Count} actions found");
    }

    [Theory]
    [InlineData(Roles.Photographer)]
    [InlineData(Roles.Videographer)]
    public void Every_other_action_answers_403(Roles role)
        => Assert.All(Actions.Where(x => !x.Anonymous),
            x => Assert.Equal(Expected.Contains(x.Name) ? null : StatusCodes.Status403Forbidden, StatusFor(role, x.Name, x.Anonymous)));

    [Fact]
    public void Other_roles_and_anonymous_actions_are_not_affected()
    {
        Assert.Null(StatusFor(Roles.Secretary, "Dashboard.Anything", false));
        Assert.Null(StatusFor(Roles.Designer, "BasicData.Anything", false));
        Assert.Null(StatusFor(Roles.Photographer, "Session.Refresh", true));
    }
}
