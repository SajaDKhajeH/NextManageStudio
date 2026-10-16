using Studio.Application.Constants;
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
        var reminders = await GetNotificationBeneficiaryReminderAsync(notification, ct);
        foreach (var reminder in reminders)
        {
            if (notification.IsCreate)
            {
                uow.NotificationSchedules.Add(reminder);
            }
            else
            {
                var ns = await uow.NotificationSchedules
                           .Where(x => x.EntityName == reminder.EntityName)
                           .Where(x => x.EntityId == reminder.EntityId)
                           .Where(x => x.TemplateId == reminder.TemplateId)
                           .FirstOrDefaultAsync(ct);

                if (ns == null)
                {
                    uow.NotificationSchedules.Add(reminder);
                }
                else
                {
                    ns.SendAt = reminder.SendAt;
                    ns.SentAt = null;
                }
            }

            await uow.SaveChangesAsync(ct);
        }

        if (notification.IsCreate /*|| notification.IsStartDateChanged*/|| notification.IsBeneficiariesChanged)
        {
            var createProject = await GetNotificationCreateProjectForBeneficiaryAsync(notification, ct);

            if (createProject != null)
            {
                var nss = await uow.NotificationSchedules
                    .Where(x => x.EntityName == createProject.EntityName)
                    .Where(x => x.EntityId == createProject.EntityId)
                    .Where(x => x.TemplateId == createProject.TemplateId)
                    .Where(x => x.Canceled == false)
                    .Where(x => x.SentAt == null)
                    .ToListAsync(ct);
                foreach (var ns in nss)
                {
                    ns.SetCancel(SeedConstants.AdminId);
                }

                uow.NotificationSchedules.Add(createProject);
                await uow.SaveChangesAsync(ct);
            }
        }
    }

    private async Task<List<NotificationSchedule>> GetNotificationBeneficiaryReminderAsync(
        CreateOrUpdateProjectEvent project,
        CancellationToken ct)
    {
        List<NotificationSchedule> result = new();
        var notificationTemplate = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.ProjectBeneficiaryReminder && x.Active)
            .SingleOrDefaultAsync(ct);

        if (notificationTemplate == null)
        {
            return result;
        }
        foreach (var date in project.ProjectStartDates)
        {
            if (date.IsStartDateChanged && date.StartDate.ToMiladi().Date >= DateTime.Now.Date)
            {
                var d = date.StartDate.ToMiladi();
                var scheduleTime = new DateTime(d.Year, d.Month, d.Day);

                result.Add(new NotificationSchedule
                 (
                     nameof(Project),
                     project.ProjectId,
                     scheduleTime.AddDays(notificationTemplate.SendDaysToEvent * -1),
                     notificationTemplate.Id
                 ));
            }
        }
        return result;
    }

    private async Task<NotificationSchedule> GetNotificationCreateProjectForBeneficiaryAsync(CreateOrUpdateProjectEvent project,
        CancellationToken ct)
    {
        var notificationTemplate = await uow.NotificationTemplates
            .AsNoTracking()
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