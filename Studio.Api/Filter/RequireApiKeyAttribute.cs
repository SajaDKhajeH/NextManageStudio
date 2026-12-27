using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Tenancy;

namespace Studio.Api.Filter;

/// <summary>
/// For server-to-server endpoints: the studio's API key is the only proof. An <c>Origin</c>, which also finds a studio and which
/// anybody can send, is not enough, and neither is an old key that follows from the studio's domain.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class RequireApiKeyAttribute : Attribute, IResourceFilter
{
    public void OnResourceExecuting(ResourceExecutingContext context)
    {
        var http = context.HttpContext;
        var key = http.Request.Headers[TenantResolver.ApiKeyHeaderName].FirstOrDefault()?.Trim();
        if (TenantApiKey.IsUnguessable(key))
            return;

        // The caller learns nothing more than from an unknown key; the log says what to do.
        if (!string.IsNullOrEmpty(key))
            http.RequestServices.GetRequiredService<ILogger<RequireApiKeyAttribute>>().LogWarning(
                "The API key of tenant {TenantId} is guessable and was refused on {Path}: give the studio a new random key",
                http.RequestServices.GetRequiredService<ICurrentTenantService>().CurrentTenant?.TenantId, http.Request.Path);
        context.Result = new ObjectResult(new ProblemDetails { Status = StatusCodes.Status403Forbidden, Title = "Forbidden" })
        {
            StatusCode = StatusCodes.Status403Forbidden
        };
    }

    public void OnResourceExecuted(ResourceExecutedContext context)
    {
    }
}
