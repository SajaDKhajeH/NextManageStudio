using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;

namespace Studio.Api.Middlewares
{
    public class UserValidationMiddleware
    {
        private readonly RequestDelegate _next;
        public UserValidationMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context)
        {
            var isAuthenticated = context.User?.Identity?.IsAuthenticated ?? false;
            if (!isAuthenticated)
            {
                var endpoint = context.GetEndpoint();
                if (endpoint != null)
                {
                    var allowAnon = endpoint.Metadata.GetMetadata<AllowAnonymousAttribute>() != null;
                    var authorize = endpoint.Metadata.GetMetadata<AuthorizeAttribute>() != null;

                    if (authorize && !allowAnon)
                    {
                        context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                        await context.Response.WriteAsync("need login!");
                        return;
                    }
                }
                await _next(context);
                return;
            }

            var userId = context.User.FindFirst("UserId")?.Value;
            var userRoleIdStr = context.User.FindFirst("UserRoleId")?.Value;
            if (!string.IsNullOrEmpty(userRoleIdStr) && (userRoleIdStr == "0" || (userRoleIdStr == "1" && userId == "1")))
            {
                await _next(context);
                return;
            }
            if (!string.IsNullOrEmpty(userId))
            {
                long.TryParse(userRoleIdStr, out long userRoleId);
                var db = context.RequestServices.GetRequiredService<IStudioUnitOfWork>();
                var user = await db.Users
                    .Where(u => u.Id == long.Parse(userId))
                    .Select(x => new { x.Active })
                    .SingleOrDefaultAsync(context.RequestAborted);

                if (user is null || !user.Active)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("User deactivated");
                    return;
                }
            }
            if (!string.IsNullOrEmpty(userRoleIdStr))
            {
                var db = context.RequestServices.GetRequiredService<IStudioUnitOfWork>();
                var userRole = await db.UserRoles
                    .Where(u => u.Id == long.Parse(userRoleIdStr))
                    .Select(x => new { x.Active })
                    .SingleOrDefaultAsync(context.RequestAborted);

                if (userRole is null || !userRole.Active)
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsync("User Role deactivated");
                    return;
                }
            }

            await _next(context);
        }
    }
}
