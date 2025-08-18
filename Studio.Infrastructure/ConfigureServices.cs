using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.BackgroundServices.Notifications;
using Studio.Infrastructure.BackgroundServices.Scheduling;
using Studio.Infrastructure.Services;
using Studio.Infrastructure.Services.PG;
using Studio.Infrastructure.Services.Sms;
using Studio.Infrastructure.Tenancy;
using System.Reflection;

namespace Studio.Infrastructure;

public static class ConfigureServices
{
    public static IServiceCollection RegisterInfrastructureServices(this IServiceCollection services)
    {
        services.AddHttpClient();

        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
        });
        services.AddHttpContextAccessor();
        services.AddMemoryCache();
        services.AddSingleton<ICurrentTenantService, TenantService>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();
        services.AddScoped<IPaymentGateway, Zarrinpal>();
        services.AddScoped<ISmsSender, KavenegarSmsSender>();
        services.AddHostedService<BirthdaySmsSenderWorker>();

        return services;
    }
}