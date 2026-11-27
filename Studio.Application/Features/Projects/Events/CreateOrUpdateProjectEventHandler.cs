using Studio.Application.Constants;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Events;

// Only beneficiary notifications belong to Project. Customer appointment SMS are owned by Schedule.
internal sealed class CreateOrUpdateProjectEventHandler(IStudioUnitOfWork uow)
    : INotificationHandler<CreateOrUpdateProjectEvent>
{
    public async Task Handle(CreateOrUpdateProjectEvent notification, CancellationToken ct)
    {
        var reminders = await GetNotificationBeneficiaryReminderAsync(notification, ct);
        foreach (var reminder in reminders)
        {
            if (notification.IsCreate)
                uow.NotificationSchedules.Add(reminder);
            else
            {
                var ns = await uow.NotificationSchedules
                    .Where(x => x.EntityName == reminder.EntityName && x.EntityId == reminder.EntityId
                        && x.TemplateId == reminder.TemplateId)
                    .FirstOrDefaultAsync(ct);
                if (ns == null)
                    uow.NotificationSchedules.Add(reminder);
                else
                {
                    ns.SendAt = reminder.SendAt;
                    ns.SentAt = null;
                }
            }
            await uow.SaveChangesAsync(ct);
        }

        if (notification.IsCreate || notification.IsBeneficiariesChanged)
        {
            var createProject = await GetNotificationCreateProjectForBeneficiaryAsync(notification, ct);
            if (createProject != null)
            {
                var nss = await uow.NotificationSchedules
                    .Where(x => x.EntityName == createProject.EntityName && x.EntityId == createProject.EntityId
                        && x.TemplateId == createProject.TemplateId && !x.Canceled && x.SentAt == null)
                    .ToListAsync(ct);
                foreach (var ns in nss)
                    ns.SetCancel(SeedConstants.AdminId);
                uow.NotificationSchedules.Add(createProject);
                await uow.SaveChangesAsync(ct);
            }
        }
    }

    private async Task<List<NotificationSchedule>> GetNotificationBeneficiaryReminderAsync(
        CreateOrUpdateProjectEvent project, CancellationToken ct)
    {
        List<NotificationSchedule> result = new();
        var template = await uow.NotificationTemplates
            .Where(x => x.Key == NotificationTemplateKeys.ProjectBeneficiaryReminder && x.Active)
            .SingleOrDefaultAsync(ct);
        if (template == null)
            return result;
        foreach (var date in project.ProjectStartDates)
        {
            if (date.IsStartDateChanged && date.StartDate.ToMiladi().Date >= DateTime.Now.Date)
            {
                var d = date.StartDate.ToMiladi();
                result.Add(new NotificationSchedule(nameof(Project), project.ProjectId,
                    d.Date.AddDays(-template.SendDaysToEvent), template.Id));
            }
        }
        return result;
    }

    private async Task<NotificationSchedule> GetNotificationCreateProjectForBeneficiaryAsync(
        CreateOrUpdateProjectEvent project, CancellationToken ct)
    {
        var template = await uow.NotificationTemplates.AsNoTracking()
            .Where(x => x.Key == NotificationTemplateKeys.ProjectBeneficiaryCreateProject && x.Active)
            .SingleOrDefaultAsync(ct);
        return template == null ? null : new NotificationSchedule(nameof(Project), project.ProjectId,
            DateTime.Now.AddHours(template.SendHoursToEvent), template.Id);
    }
}
