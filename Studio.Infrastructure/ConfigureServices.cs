using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.BackgroundServices.Notifications;
using Studio.Infrastructure.Services;
using Studio.Infrastructure.Services.FileUpload;
using Studio.Infrastructure.Services.Payments;
using Studio.Infrastructure.Services.Payments.PG.NovinArian;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal;
using Studio.Infrastructure.Services.Payments.PG.ZarrinpalPG;
using Studio.Infrastructure.Services.Sms;
using Studio.Infrastructure.Tenancy;
using System.Reflection;

namespace Studio.Infrastructure;

public static class ConfigureServices
{
    public static IServiceCollection RegisterInfrastructureServices(
        this IServiceCollection services,
        IConfiguration config)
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
        services.AddScoped<IFileUploader, FtpUploader>();

        services.Configure<NovinOptions>(config.GetSection("Novin"));
        services.AddHttpClient<NovinPaymentGateway>();
        services.AddScoped<NovinPaymentGateway>();

        services.Configure<ZarinpalOptions>(config.GetSection("Zarinpal"));
        services.AddHttpClient<ZarinpalPaymentGateway>();
        services.AddScoped<ZarinpalPaymentGateway>();

        services.AddScoped<IPaymentGatewayConfigService, NovinPaymentGatewayConfigService>();

        services.AddScoped<IPaymentGatewaySelector, PaymentGatewaySelector>();


        services.AddScoped<ISmsSender, KavenegarSmsSender>();
        services.AddScoped<IShortUrlFactory, ShortUrlFactory>();
        
        services.AddHostedService<BirthdaySmsSenderWorker>();
        services.AddHostedService<MinutelySmsSenderWorker>();

        return services;
    }
}