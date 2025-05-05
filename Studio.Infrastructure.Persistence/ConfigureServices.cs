using Studio.Application.Common;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Studio.Infrastructure.Persistence;

public static class ConfigureServices
{
    public static IServiceCollection RegisterPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<AuditableEntityInterceptor>();
        var cs = configuration.GetConnectionString("StudioConnectionString")?.ToString();
        services.AddDbContext<StudioDbContext>(options =>
             options.UseSqlServer(cs,
                 builder => builder.MigrationsAssembly(typeof(StudioDbContext).Assembly.FullName)));

        services.AddScoped<IApplicationUnitOfWork, ApplicationUnitOfWork>();

        return services;
    }
}