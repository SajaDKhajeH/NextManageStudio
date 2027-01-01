using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Families;
using Studio.Domain.Repositories;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.Infrastructure.Persistence.Options;
using Studio.Infrastructure.Persistence.Readers;
using Studio.Infrastructure.Persistence.Repositories;
using System.Diagnostics;

namespace Studio.Infrastructure.Persistence;

public static class ConfigureServices
{
    public static IServiceCollection RegisterPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DatabaseOptions>()
            .BindConfiguration(DatabaseOptions.SectionName)
            .Configure<IConfiguration>((options, config) =>
                options.ConnectionString = config.GetConnectionString(DatabaseOptions.ConnectionStringName) ?? string.Empty)
            .Validate(o => !string.IsNullOrWhiteSpace(o.ConnectionString),
                $"ConnectionStrings:{DatabaseOptions.ConnectionStringName} is required.")
            .ValidateOnStart();

        services.AddOptions<TenantUrlOptions>()
            .BindConfiguration(TenantUrlOptions.SectionName)
            .Validate(o => o.DefaultScheme is "http" or "https",
                $"{TenantUrlOptions.SectionName}:{nameof(TenantUrlOptions.DefaultScheme)} must be \"http\" or \"https\".")
            .ValidateOnStart();

        services.AddOptions<TenancyCacheOptions>()
            .BindConfiguration(TenancyCacheOptions.SectionName)
            .Validate(o => o.Duration > TimeSpan.Zero && o.NotFoundDuration >= TimeSpan.Zero,
                $"{TenancyCacheOptions.SectionName} durations must be positive.")
            .ValidateOnStart();

        services.AddMemoryCache();
        services.AddSingleton<ISqlConnectionFactory, SqlConnectionFactory>();
        services.AddSingleton<ITenantDirectory, TenantDirectory>();

        services.AddScoped<AuditableEntityInterceptor>();
        // Single shared EF model: tenant isolation is done by per-query parameterized filters
        // (see StudioDbContext.QueryFilters.cs), not by a per-tenant model cache key.
        services.AddDbContext<StudioDbContext>((provider, options) =>
        {
            options.UseSqlServer(provider.GetRequiredService<IOptions<DatabaseOptions>>().Value.ConnectionString,
                builder => builder.MigrationsAssembly(typeof(StudioDbContext).Assembly.FullName));
#if DEBUG
            options.LogTo(
                    message => Debug.WriteLine(message),
                    new[] { DbLoggerCategory.Database.Command.Name },
                    Microsoft.Extensions.Logging.LogLevel.Information)
                .EnableSensitiveDataLogging()
                .EnableDetailedErrors();
#endif
        });

        services.AddScoped<IStudioUnitOfWork, StudioUnitOfWork>();
        services.AddScoped<IShortUrlRepo, ShortUrlRepo>();
        services.AddScoped<ISettingRepo, SettingRepo>();
        services.AddScoped<IOtpChallengeStore, OtpChallengeStore>();
        services.AddScoped<ICaptchaStore, CaptchaStore>();
        services.AddScoped<ILoginThrottleStore, LoginThrottleStore>();
        services.AddScoped<IUserSessionStore, UserSessionStore>();
        services.AddScoped<IMoneyUnitStore, MoneyUnitStore>();
        services.AddScoped<ICustomerSessionStore, CustomerSessionStore>();
        services.AddScoped<Studio.Application.Features.ProjectPhotos.IProjectPhotoStore, ProjectPhotoStore>();
        services.AddScoped<IImpersonationStore, ImpersonationStore>();
        services.AddScoped<ISupportTicketStore, SupportTicketStore>();
        services.AddScoped<IAuthDataCleanupStore, AuthDataCleanupStore>(); // AUTH 5
        services.AddScoped<ITwoFactorStore, TwoFactorStore>();
        // Keys live in the database: a file key ring under IIS can be lost on a recycle or redeploy. The fixed
        // application name keeps them readable when the site moves to another folder.
        services.AddDataProtection()
            .SetApplicationName("Studio.Api")
            .PersistKeysToDbContext<StudioDbContext>();
        services.AddScoped<Studio.Application.Features.StaffPay.IStaffPayStore, StaffPayStore>();
        services.AddScoped<Studio.Application.Features.Alerts.IAlertStore, AlertStore>(); // Alert Center V2
        services.AddScoped<Studio.Application.Features.CustomerProfile.ICustomerProfileReader, Studio.Infrastructure.Persistence.Repositories.CustomerProfileReader>();
        services.AddScoped<Studio.Application.Features.PersonnelProfile.IPersonnelProfileReader, Studio.Infrastructure.Persistence.Repositories.PersonnelProfileReader>();
        services.AddScoped<Studio.Application.Features.Alerts.IAlertSourceReader, AlertSourceReader>();
        services.AddScoped<Studio.Application.Features.ProjectReturns.IProjectReturnStore, ProjectReturnStore>();
        services.AddScoped<Studio.Application.Features.Reports.IReportReader, ReportReader>();
        services.AddScoped<Studio.Application.Features.Flows.IFlowStore, FlowStore>();
        services.AddScoped<Studio.Application.Features.StaffDay.IStaffDayReader, StaffDayReader>();
        services.AddScoped<Studio.Application.Features.Surveys.Runtime.ISurveyTransitionReader, SurveyTransitionReader>();
        services.AddScoped<IEntityUsageChecker, EntityUsageChecker>(); // APP-403
        services.AddScoped<IFamilyEventsReader, FamilyEventsReader>();
        services.AddSingleton<IUserDisplayNameReader, UserDisplayNameReader>();

        return services;
    }
}