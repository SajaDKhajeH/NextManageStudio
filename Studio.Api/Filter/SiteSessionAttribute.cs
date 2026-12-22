using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Studio.Application.Common.Interfaces;

namespace Studio.Api.Filter;

/// <summary>
/// Requires the booking session token (header <c>X-Site-Session</c>) and checks that it was issued for the studio this request
/// resolved to: a token of one studio is refused on another studio's website. The proven mobile is then available through
/// <see cref="ISiteSessionContext"/>. A missing or bad token answers 401 with one message, whatever the reason.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class SiteSessionAttribute : Attribute, IAsyncActionFilter
{
    public const string HeaderName = "X-Site-Session";
    public const string ItemKey = "SiteSessionMobile";
    public const string Unauthorized = "نشست تأیید موبایل معتبر نیست. دوباره موبایل خود را تأیید کنید.";

    public Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var services = context.HttpContext.RequestServices;
        var tenant = services.GetRequiredService<ICurrentTenantService>().CurrentTenant;
        var read = services.GetRequiredService<ISiteSessionTokens>().TryRead(context.HttpContext.Request.Headers[HeaderName].ToString());
        if (tenant is null || read is null || read.Value.TenantId != tenant.TenantId)
        {
            context.Result = new ObjectResult(new ProblemDetails { Status = StatusCodes.Status401Unauthorized, Title = "Unauthorized", Detail = Unauthorized })
            { StatusCode = StatusCodes.Status401Unauthorized };
            return Task.CompletedTask;
        }

        context.HttpContext.Items[ItemKey] = read.Value.Mobile;
        return next();
    }
}

/// <summary>Reads what <see cref="SiteSessionAttribute"/> stored for this request.</summary>
public sealed class SiteSessionContext(IHttpContextAccessor accessor) : ISiteSessionContext
{
    public string Mobile => accessor.HttpContext?.Items[SiteSessionAttribute.ItemKey] as string;
}
