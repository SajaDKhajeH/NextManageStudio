using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Studio.Application.Features.Permissions.Queries.CanOpenPage;
using Studio.Domain.Enums;

namespace Studio.Api.Filter;

/// <summary>
/// Answers 403 unless the caller was granted <paramref name="page"/> («دسترسی صفحات»; an Admin always is). For the writes of
/// a page whose reads are shared with other pages. It narrows the action's own role policy and never replaces it.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequirePageAttribute(Pages page) : Attribute, IAsyncActionFilter
{
    public const string Message = "شما به این بخش دسترسی ندارید";

    public Pages Page { get; } = page;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var mediator = context.HttpContext.RequestServices.GetRequiredService<IMediator>();
        if (!await mediator.Send(new CanOpenPageQuery(Page), context.HttpContext.RequestAborted))
        {
            context.Result = new ObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = Message,
                Detail = Message
            }) { StatusCode = StatusCodes.Status403Forbidden };
            return;
        }

        await next();
    }
}
