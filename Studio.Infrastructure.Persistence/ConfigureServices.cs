using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Families;
using Studio.Domain.Repositories;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.Infrastructure.Persistence.Readers;
using Studio.Infrastructure.Persistence.Repositories;
using System.Data;
using System.Diagnostics;

namespace Studio.Infrastructure.Persistence;

public static class ConfigureServices
{
    public static IServiceCollection RegisterPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        string connectionString = configuration.GetConnectionString("StudioConnectionString") ?? "";

        services.AddScoped<ISqlConnectionFactory>(provider =>
            new SqlConnectionFactory(connectionString));

        services.AddScoped<AuditableEntityInterceptor>();
        services.AddDbContext<StudioDbContext>((provider, options) =>
             options.UseSqlServer(connectionString,
                 builder => builder.MigrationsAssembly(typeof(StudioDbContext).Assembly.FullName))

#if DEBUG
            //.LogTo(Console.WriteLine, Microsoft.Extensions.Logging.LogLevel.Information)
            .LogTo(
        message => Debug.WriteLine(message),
        new[] { DbLoggerCategory.Database.Command.Name },
        Microsoft.Extensions.Logging.LogLevel.Information)
           .EnableSensitiveDataLogging()
           .EnableDetailedErrors()
#endif
           .ReplaceService<IModelCacheKeyFactory, TenantModelCacheKeyFactory>());

        services.AddScoped<IStudioUnitOfWork, StudioUnitOfWork>();
        services.AddScoped<IShortUrlRepo, ShortUrlRepo>();
        services.AddScoped<ISettingRepo, SettingRepo>();
        services.AddScoped<IFamilyEventsReader, FamilyEventsReader>();

        return services;
    }
}