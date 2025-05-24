using Studio.Application.Common;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System.Data;

namespace Studio.Infrastructure.Persistence;

public static class ConfigureServices
{
    public static IServiceCollection RegisterPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<StudioDbContext>(options =>
             options.UseSqlServer(configuration.GetConnectionString("StudioConnectionString"),
                 builder => builder.MigrationsAssembly(typeof(StudioDbContext).Assembly.FullName)));

        // Add DbConnectionFactory
        services.AddSingleton<IDbConnectionFactory>(provider =>
            new DbConnectionFactory(configuration.GetConnectionString("StudioConnectionString")));

        // Add IDbConnection as a scoped dependency
        services.AddScoped<IDbConnection>(provider =>
            provider.GetRequiredService<IDbConnectionFactory>().CreateConnection());

        services.AddScoped<IStudioUnitOfWork, StudioUnitOfWork>();

        return services;
    }
}