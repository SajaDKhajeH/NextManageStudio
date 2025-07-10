using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using System.Data;

namespace Studio.Infrastructure.Persistence;

public static class ConfigureServices
{
    public static IServiceCollection RegisterPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("StudioConnectionString") ?? "";

        services.AddSingleton<IDbConnectionFactory>(provider =>
            new DbConnectionFactory(connectionString));

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<StudioDbContext>((provider, options) =>
             options.UseSqlServer(connectionString,
                 builder => builder.MigrationsAssembly(typeof(StudioDbContext).Assembly.FullName))
             .LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information)
             .ReplaceService<IModelCacheKeyFactory, TenantModelCacheKeyFactory>());


        // Add IDbConnection as a scoped dependency
        services.AddScoped<IDbConnection>(provider =>
            provider.GetRequiredService<IDbConnectionFactory>().CreateConnection());

        services.AddScoped<IStudioUnitOfWork, StudioUnitOfWork>();

        return services;
    }
}