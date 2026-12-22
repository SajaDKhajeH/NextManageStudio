using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Studio.Application.Features.TenantFeatures;

namespace Studio.Api.Filter;

/// <summary>Answers 403 for every action of a module the platform did not make available to the current tenant.</summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireTenantFeatureAttribute(string key) : Attribute, IAsyncActionFilter
{
    public string Key { get; } = key;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // An action with no tenant of its own (public images) checks the module itself, from the row it serves.
        if (context.ActionDescriptor.EndpointMetadata.OfType<Studio.Shared.Attributes.AllowAnonymousTenantAttribute>().Any())
        {
            await next();
            return;
        }

        var mediator = context.HttpContext.RequestServices.GetRequiredService<IMediator>();
        if (!await mediator.Send(new IsTenantFeatureEnabledQuery(Key), context.HttpContext.RequestAborted))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Forbidden",
                Detail = TenantFeatureStore.UnavailableMessage
            }) { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        await next();
    }
}
