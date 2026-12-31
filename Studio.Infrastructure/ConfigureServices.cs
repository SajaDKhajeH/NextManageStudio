using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Contracts;
using Studio.Application.Common.Interfaces.Config;
using Studio.Infrastructure.BackgroundServices.Notifications;
using Studio.Infrastructure.Services;
using Studio.Infrastructure.Services.Export;
using Studio.Infrastructure.Services.FileUpload;
using Studio.Infrastructure.Services.Payments;
using Studio.Infrastructure.Services.Payments.PG.NovinArian;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal;
using Studio.Infrastructure.Services.Security;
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
        services.AddScoped<IClientInfoAccessor, ClientInfoAccessor>();
        services.AddScoped<IExportService, ExcelExportService>();
        services.AddScoped<Studio.Application.Features.StaffPay.IStaffPayExporter, StaffPayExporter>();
        services.AddScoped<Studio.Application.Features.Reports.IReportExporter, ReportExporter>();
        services.AddScoped<IExecutionPerformanceExporter, ExecutionPerformanceExporter>();

        services.AddSingleton<IContractDocumentEngine, Studio.Infrastructure.Services.Contracts.OpenXmlContractEngine>();

        services.AddScoped<IFileUploader, FtpUploader>();
        services.AddSingleton<Studio.Application.Features.ProjectPhotos.ITenantFileStorage, FtpTenantFileStorage>(); // keeps connections
        services.AddSingleton<Studio.Application.Features.ProjectPhotos.IStorageSecretProtector, StorageSecretProtector>();

        services.Configure<NovinOptions>(config.GetSection("Novin"));
        services.AddHttpClient<NovinPaymentGateway>();
        services.AddScoped<NovinPaymentGateway>();

        services.Configure<ZarinpalOptions>(config.GetSection("Zarinpal"));
        services.AddHttpClient<ZarinpalPaymentGateway>();
        services.AddScoped<ZarinpalPaymentGateway>();

        services.AddScoped<IPaymentGatewayConfigService, PaymentGatewayConfigService>();

        services.AddScoped<IPaymentGatewaySelector, PaymentGatewaySelector>();


        // SEC-I03: named client without request logging (the URI used to carry the API key, phone and OTP).
        services.AddHttpClient(KavenegarSmsSender.HttpClientName, c =>
            {
                c.BaseAddress = KavenegarSmsSender.BaseAddress;
                c.Timeout = TimeSpan.FromSeconds(15);
            })
            .RemoveAllLoggers();
        services.AddOptions<Studio.Application.Common.SmsOptions>()
            .BindConfiguration(Studio.Application.Common.SmsOptions.SectionName);
        services.AddScoped<KavenegarSmsSender>();
        services.AddScoped<ISmsSender, SupportChannelSmsSender>(); // Kavenegar, or the error-report chat on stage
        services.AddSingleton<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddSingleton<ITwoFactorCrypto, TwoFactorCrypto>(); // AUTH 2
        // SEC-A06: GDI+ renderer is Windows-only (System.Drawing.Common); a cross-platform renderer is BUILD-02.
        if (OperatingSystem.IsWindows())
            services.AddSingleton<ICaptchaImageRenderer, Services.Captcha.GdiCaptchaImageRenderer>();
        services.AddScoped<IShortUrlFactory, ShortUrlFactory>();



        // Release notes («به‌روزرسانی‌ها»): production copies them from stage; both are inactive until the ReleaseNotes section is configured.
        services.AddOptions<Studio.Application.Features.ReleaseNotes.Sync.ReleaseNoteSyncOptions>()
            .BindConfiguration(Studio.Application.Features.ReleaseNotes.Sync.ReleaseNoteSyncOptions.SectionName);
        services.AddHttpClient(Studio.Infrastructure.ReleaseNotes.HttpReleaseNoteSource.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false }); // the key must not follow a redirect
        services.AddScoped<Studio.Application.Features.ReleaseNotes.Sync.IReleaseNoteSource, Studio.Infrastructure.ReleaseNotes.HttpReleaseNoteSource>();
        services.AddHostedService<Studio.Infrastructure.ReleaseNotes.ReleaseNoteSyncWorker>();
        // Alert Center V2: evaluation worker + the hint box the DbContext's save interceptor writes to.
        services.AddOptions<Studio.Application.Features.Alerts.AlertEvaluationOptions>()
            .BindConfiguration(Studio.Application.Features.Alerts.AlertEvaluationOptions.SectionName)
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<Studio.Infrastructure.BackgroundServices.Alerts.AlertEvaluationSignal>();
        services.AddSingleton<Studio.Application.Features.Alerts.IAlertEvaluationSignal>(
            sp => sp.GetRequiredService<Studio.Infrastructure.BackgroundServices.Alerts.AlertEvaluationSignal>());
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.Alerts.AlertEvaluationWorker>();
        services.AddSingleton<Studio.Infrastructure.BackgroundServices.Flows.FlowSignal>();
        services.AddSingleton<Studio.Application.Features.Flows.IFlowSignal>(
            sp => sp.GetRequiredService<Studio.Infrastructure.BackgroundServices.Flows.FlowSignal>());
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.Flows.FlowWorker>();
        services.AddOptions<Studio.Application.Features.Surveys.Runtime.SurveyOptions>()
            .BindConfiguration(Studio.Application.Features.Surveys.Runtime.SurveyOptions.SectionName);
        services.AddSingleton<Studio.Application.Features.Surveys.Runtime.ISurveyTokenService, Studio.Infrastructure.Services.Surveys.SurveyTokenService>();
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.Surveys.SurveyWorker>();
        // AUTH 5: deletes expired sessions, tickets, devices, throttle counters and old sign-in log rows; off by default.
        services.AddOptions<Studio.Application.Features.Authentication.AuthCleanupOptions>()
            .BindConfiguration(Studio.Application.Features.Authentication.AuthCleanupOptions.SectionName)
            .ValidateDataAnnotations().ValidateOnStart();
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.AuthCleanupWorker>();
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.SiteUnpaidBookingWorker>();
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.SiteSmsWorker>();
        services.AddHostedService<BirthdaySmsSenderWorker>();
        services.AddHostedService<MinutelySmsSenderWorker>();

        // Customer error reports. Tokens are part of the request address, so this client does not log requests.
        services.AddOptions<Studio.Application.Features.SupportTickets.SupportTicketOptions>()
            .BindConfiguration(Studio.Application.Features.SupportTickets.SupportTicketOptions.SectionName);
        services.AddHttpClient(Studio.Infrastructure.Services.Support.SupportBotNotifier.HttpClientName, c => c.Timeout = TimeSpan.FromSeconds(15))
            .ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false })
            .RemoveAllLoggers();
        services.AddSingleton<ISupportNotifier, Studio.Infrastructure.Services.Support.TelegramSupportNotifier>();
        services.AddSingleton<ISupportNotifier, Studio.Infrastructure.Services.Support.EitaaSupportNotifier>();
        services.AddScoped<Studio.Application.Features.SupportTickets.SupportNoticeDispatcher>();
        services.AddHostedService<Studio.Infrastructure.BackgroundServices.SupportNoticeWorker>();

        return services;
    }
}