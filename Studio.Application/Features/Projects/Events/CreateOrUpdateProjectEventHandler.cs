using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Events;

internal sealed class CreateOrUpdateProjectEventHandler (IStudioUnitOfWork uow
): INotificationHandler<CreateOrUpdateProjectEvent>
{

    public async Task Handle(CreateOrUpdateProjectEvent notification, CancellationToken ct)
    {
        if (!notification.IsCreate)
            return;

        var reminder = await GetNotificationBeneficiaryReminderAsync(notification, ct);
        if (reminder != null)
        {
            uow.NotificationSchedules.Add(reminder);
            await uow.SaveChangesAsync(ct);
        }
        
        var createProject = await GetNotificationCreateProjectForBeneficiaryAsync(notification, ct);
        if (createProject != null)
        {
            uow.NotificationSchedules.Add(createProject);
            await uow.SaveChangesAsync(ct);
        }
    }

    private async Task<NotificationSchedule> GetNotificationBeneficiaryReminderAsync(CreateOrUpdateProjectEvent project,
        CancellationToken ct)
    {
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.ProjectBeneficiaryReminder && x.Active)
            .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
             return null;
        }

        var d = project.StartDate.ToMiladi();
        var scheduleTime = new DateTime(d.Year, d.Month, d.Day);

        return new NotificationSchedule
        (
            nameof(Project),
            project.ProjectId,
            scheduleTime.AddDays(notificationTemplate.SendDaysToEvent)
        );
    }
    
    private async Task<NotificationSchedule> GetNotificationCreateProjectForBeneficiaryAsync(CreateOrUpdateProjectEvent project,
        CancellationToken ct)
    {
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.ProjectBeneficiaryCreateProject && x.Active)
            .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
            return null;
        }


        return new NotificationSchedule
        (
            nameof(Project),
            project.ProjectId,
            DateTime.Now.AddHours(notificationTemplate.SendHoursToEvent)
        );
    }
}