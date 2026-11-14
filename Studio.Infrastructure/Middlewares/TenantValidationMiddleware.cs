using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Tenancy;
using Studio.Shared.Attributes;
using Studio.Shared.Tenancy;

namespace Studio.Infrastructure.Middlewares;

/// <summary>
/// Resolves the tenant for the request and attaches it to <c>HttpContext.Items["TenantContext"]</c>.
/// Must run after <c>UseRouting</c> (reads endpoint metadata for <see cref="AllowAnonymousTenantAttribute"/>).
/// </summary>
public sealed class TenantValidationMiddleware(RequestDelegate next, ILogger<TenantValidationMiddleware> logger)
{
    public const string TenantContextItemKey = "TenantContext";

    public async Task InvokeAsync(HttpContext context, ITenantDirectory tenantDirectory, IProblemDetailsService problemDetailsService)
    {
        if (context.GetEndpoint()?.Metadata.GetMetadata<AllowAnonymousTenantAttribute>() is not null)
        {
            await next(context);
            return;
        }

        var resolved = TenantResolver.ResolveTenant(context, logger);
        if (resolved is null || string.IsNullOrWhiteSpace(resolved.Value))
        {
            logger.LogWarning("Tenant resolution failed: no usable tenant identifier on {Method} {Path} from {RemoteIp}",
                context.Request.Method, context.Request.Path, context.Connection.RemoteIpAddress);
            await WriteForbiddenAsync(context, problemDetailsService);
            return;
        }

        var ct = context.RequestAborted;
        var tenant = resolved.Type == TenantResolveType.ApiKey
            ? await tenantDirectory.FindActiveByApiKeyAsync(resolved.Value, ct)
            : await tenantDirectory.FindActiveByDomainAsync(resolved.Value, ct);

        if (tenant is null)
        {
            // Never log the raw API key.
            logger.LogWarning("Tenant not found or inactive for {ResolveType} {Identifier} on {Path} from {RemoteIp}",
                resolved.Type,
                resolved.Type == TenantResolveType.ApiKey ? "<redacted>" : resolved.Value,
                context.Request.Path, context.Connection.RemoteIpAddress);
            await WriteForbiddenAsync(context, problemDetailsService);
            return;
        }

        context.Items[TenantContextItemKey] = tenant;
        await next(context);
    }

    private static async Task WriteForbiddenAsync(HttpContext context, IProblemDetailsService problemDetailsService)
    {
        // Deliberately generic: do not reveal whether the identifier was missing, unknown or inactive.
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status403Forbidden,
                Title = "Forbidden"
            }
        });
    }
}
