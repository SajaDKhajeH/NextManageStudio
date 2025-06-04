using Microsoft.AspNetCore.Builder;

namespace Studio.Infrastructure.Middlewares;

public static class ConfigureMiddlewares
{
    public static void ConfigureInfrastructureMiddlewares(this WebApplication app)
    {
        app.UseMiddleware<TenantValidationMiddleware>();
    }
}
