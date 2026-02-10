using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Events;

internal sealed class CreateOrUpdateProjectEventHandler(IStudioUnitOfWork uow
) : INotificationHandler<CreateOrUpdateProjectEvent>
{

    public async Task Handle(CreateOrUpdateProjectEvent notification, CancellationToken ct)
    {

        var reminder = await GetNotificationBeneficiaryReminderAsync(notification, ct);
        if (reminder != null)
        {
            if (notification.IsCreate)
            {
                if (notification.StartDate.ToMiladi().Date >= DateTime.Now.Date)
                    uow.NotificationSchedules.Add(reminder);
            }
            else
            {
                if (notification.IsStartDateChanged)
                {
                    var ns = await uow.NotificationSchedules
                       .Where(x => x.EntityName == reminder.EntityName)
                       .Where(x => x.EntityId == reminder.EntityId)
                       .FirstOrDefaultAsync(ct);

                    if (ns == null)
                    {
                        if (notification.StartDate.ToMiladi().Date >= DateTime.Now.Date)
                            uow.NotificationSchedules.Add(reminder);
                    }
                    else
                    {
                        ns.SendAt = reminder.SendAt;
                    }
                }
            }

            await uow.SaveChangesAsync(ct);
        }

        if (notification.HasNewBeneficiaries)
        {
            var createProject = await GetNotificationCreateProjectForBeneficiaryAsync(notification, ct);
            if (createProject != null)
            {
                uow.NotificationSchedules.Add(createProject);
                await uow.SaveChangesAsync(ct);
            }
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
            scheduleTime.AddDays(notificationTemplate.SendDaysToEvent * -1),
            notificationTemplate.Id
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
            DateTime.Now.AddHours(notificationTemplate.SendHoursToEvent),
            notificationTemplate.Id
        );
    }
}