using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Studio.Application.Common.Behaviours;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Families.Services;
using Studio.Application.Notifications.Rendering;
using Studio.Application.Services.Logging;
using Studio.Domain.Events;
using System.Reflection;

namespace Studio.Application;

public static class ConfigureServices
{
    public static IServiceCollection RegisterApplicationServices(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly());
        services.AddMediatR(cfg =>
        {
            cfg.RegisterServicesFromAssembly(Assembly.GetExecutingAssembly());
            cfg.AddBehavior(typeof(IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
        });
        services.AddLocalization(options => options.ResourcesPath = "Resources");

        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        services.AddSingleton<INotificationTemplateRenderer, NotificationTemplateRenderer>();
        services.AddScoped<IProjectActivityLogger, ProjectActivityLogger>();
        services.AddScoped<Features.Contracts.ContractValueResolver>();
        services.AddScoped<Features.Tenants.MoneyUnit.MoneyUnitChanges>();
        services.AddScoped<ILoginAuditLogger, LoginAuditLogger>();
        services.AddScoped<Features.Authentication.AuthDataCleanup>(); // AUTH 5
        services.AddScoped<Features.Authentication.Sessions.StaffSessionIssuer>(); // AUTH 1
        services.AddScoped<Features.Authentication.TwoFactor.TwoFactorService>(); // AUTH 2
        services.AddScoped<Features.Families.Occasions.OccasionSmsPlanner>();
        services.AddScoped<Features.Families.Occasions.OccasionSmsDelivery>();
        services.AddScoped<ISendNotificationService, SendNotificationService>();
        services.AddScoped<Features.Schedules.Notifications.IScheduleNotifications, Features.Schedules.Notifications.ScheduleNotifications>();
        services.AddScoped<Features.Projects.Notifications.IProjectNotifications, Features.Projects.Notifications.ProjectNotifications>();
        services.AddScoped<Features.Schedules.Notifications.ScheduleNotificationDelivery>();
        services.AddScoped<Features.Users.StaffManagement.IStaffManagementGuard, Features.Users.StaffManagement.StaffManagementGuard>(); // SEC-A03
        services.AddScoped<Features.ReleaseNotes.Sync.ReleaseNoteSynchronizer>();
        services.AddScoped<Features.Projects.IProjectAccessService, Features.Projects.ProjectAccessService>(); // SEC-P04
        services.AddScoped<Features.ProjectReturns.ProjectReturnRecorder>();
        services.AddScoped<Features.Flows.FlowScope>();
        services.AddScoped<Features.Flows.FlowProcessor>();
        services.AddScoped<Features.Flows.FlowSmsDelivery>();
        services.AddScoped<Features.Alerts.IAlertAccess, Features.Alerts.AlertAccess>(); // Alert Center V2
        services.AddScoped<Features.CustomerProfile.ICustomerProfileAccess, Features.CustomerProfile.CustomerProfileAccess>();
        services.AddScoped<Features.Site.Admin.ISiteRequestAccess, Features.Site.Admin.SiteRequestAccess>();
        services.AddScoped<Features.PersonnelProfile.IPersonnelProfileAccess, Features.PersonnelProfile.PersonnelProfileAccess>();
        services.AddScoped<Features.StaffPay.StaffPayWriter>();
        services.AddScoped<Features.Reports.ReportBuilder>();
        services.AddScoped<Features.Alerts.AlertEvaluationService>();
        services.AddScoped<Features.Alerts.Notifications.AlertSmsDeliveryService>();
        services.AddScoped<Features.Surveys.Runtime.SurveyInvitationBuilder>();
        services.AddScoped<Features.Surveys.Runtime.SurveyDispatchService>();
        services.AddScoped<Features.Surveys.Runtime.SurveyFollowupService>();


        return services;
    }
}