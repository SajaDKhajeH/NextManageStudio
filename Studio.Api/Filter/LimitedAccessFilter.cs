using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.AspNetCore.Mvc.Filters;
using Studio.Api.Authorization;

namespace Studio.Api.Filter;

/// <summary>Global filter: refuses everything outside <see cref="LimitedAccess"/> to a role with a limited login.</summary>
internal sealed class LimitedAccessFilter(ILogger<LimitedAccessFilter> logger) : IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        // An anonymous action gives a signed-in photographer nothing that a visitor without a token does not get.
        if (context.ActionDescriptor.EndpointMetadata.OfType<IAllowAnonymous>().Any()
            || context.ActionDescriptor is not ControllerActionDescriptor action)
            return;

        var name = $"{action.ControllerName}.{action.ActionName}";
        if (LimitedAccess.IsAllowed(context.HttpContext.User, name))
            return;

        logger.LogInformation("Refused {Action} to a role with limited access.", name);
        context.Result = new ObjectResult(new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = LimitedAccess.Message,
            Detail = LimitedAccess.Message
        })
        { StatusCode = StatusCodes.Status403Forbidden };
    }
}
