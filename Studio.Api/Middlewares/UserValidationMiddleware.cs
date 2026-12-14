using Microsoft.Extensions.Options;
using Studio.Application.Features.Authentication;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Queries.ValidateSession;
using Studio.Shared.Constants;

namespace Studio.Api.Middlewares;

/// <summary>
/// Rejects otherwise-valid staff tokens whose user or user-role has been deactivated/deleted since login.
/// Runs after authentication/authorization (unauthenticated access to protected endpoints is already rejected there).
/// Customer tokens (<c>UserRoleId = 0</c>, issued by OTP login) are not staff users and are not checked here.
/// </summary>
public sealed class UserValidationMiddleware(RequestDelegate next, ILogger<UserValidationMiddleware> logger)
{
    private const string CustomerUserRoleId = "0";

    public async Task InvokeAsync(
        HttpContext context, ISender sender, ICurrentTenantService tenantService, IProblemDetailsService problemDetailsService)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            await next(context);
            return;
        }

        // MAJ-10: the tenant is resolved from client-controlled headers; a token may only be used with the tenant it
        // was issued for (tokens issued before this claim existed are still validated by the tenant-filtered query below).
        var tokenTenantClaim = context.User.FindFirst(StudioClaimTypes.TenantId)?.Value;
        var requestTenantId = tenantService.CurrentTenant?.TenantId ?? 0;
        if (tokenTenantClaim is not null
            && (!int.TryParse(tokenTenantClaim, out var tokenTenantId) || tokenTenantId != requestTenantId))
        {
            logger.LogWarning("Rejected token issued for tenant {TokenTenant} on a request resolved to tenant {RequestTenant}.",
                tokenTenantClaim, requestTenantId);
            await WriteUnauthorizedAsync(context, problemDetailsService);
            return;
        }

        // Platform accounts have no database row: the token is valid only while the account is still configured.
        if (context.User.IsInRole(PlatformOptions.RoleName))
        {
            var userName = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
                           ?? context.User.FindFirst(JwtRegisteredClaimNames.NameId)?.Value;
            var platform = context.RequestServices.GetRequiredService<IOptionsMonitor<PlatformOptions>>().CurrentValue;
            if (platform.Find(userName) is null)
            {
                logger.LogWarning("Rejected token of a platform account that is no longer configured.");
                await WriteUnauthorizedAsync(context, problemDetailsService);
                return;
            }

            await next(context);
            return;
        }

        var userIdClaim = context.User.FindFirst(StudioClaimTypes.UserId)?.Value;
        var userRoleIdClaim = context.User.FindFirst(StudioClaimTypes.UserRoleId)?.Value;

        if (userRoleIdClaim == CustomerUserRoleId)
        {
            await next(context);
            return;
        }

        long.TryParse(userIdClaim, out var userId);
        long.TryParse(userRoleIdClaim, out var userRoleId);

        // AUTH 1: once sessions are on, a staff token needs one. A token that names one is checked against it either
        // way, so signing out keeps working if the switch is turned back off.
        var sidClaim = context.User.FindFirst(StudioClaimTypes.SessionId)?.Value;
        Guid? sid = null;
        if (sidClaim is not null)
            sid = Guid.TryParse(sidClaim, out var parsed) ? parsed : Guid.Empty;
        else if (context.RequestServices.GetRequiredService<IOptionsMonitor<AuthSessionOptions>>().CurrentValue.Enabled)
        {
            await WriteUnauthorizedAsync(context, problemDetailsService);
            return;
        }

        if (!await sender.Send(new ValidateUserSessionQuery(userId, userRoleId, sid), context.RequestAborted))
        {
            logger.LogWarning("Rejected token for inactive/unknown user {UserId} (user-role {UserRoleId}).", userId, userRoleId);
            await WriteUnauthorizedAsync(context, problemDetailsService);
            return;
        }

        await next(context);
    }

    private static async Task WriteUnauthorizedAsync(HttpContext context, IProblemDetailsService problemDetailsService)
    {
        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
        await problemDetailsService.WriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            ProblemDetails = new ProblemDetails
            {
                Status = StatusCodes.Status401Unauthorized,
                Title = "Unauthorized"
            }
        });
    }
}
