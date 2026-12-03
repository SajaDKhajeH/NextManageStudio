using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.NotificationTemplates.Commands.SaveProjectTypeTemplates;

public class SaveProjectTypeTemplatesCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveProjectTypeTemplatesCommand, Result>
{
    public async Task<Result> Handle(SaveProjectTypeTemplatesCommand request, CancellationToken ct)
    {
        var projectTypeExists = await uow.Items
            .AnyAsync(x => x.Id == request.ProjectTypeId && x.CategoryId == (short)Categories.ProjectType, ct);
        if (!projectTypeExists)
            return Result.NotFound("نوع پروژه یافت نشد!");

        // Single transaction: all messages of the project type are stored atomically together with the
        // re-timing of reminders that are already queued. The lock serialises with schedule notification staging.
        return await uow.ExecuteInTransactionAsync(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);

            var existing = await uow.ProjectTypeNotificationTemplates
                .Where(x => x.ProjectTypeId == request.ProjectTypeId)
                .ToDictionaryAsync(x => x.Key, txCt);

            var reminderHoursChanged = false;
            foreach (var input in request.Templates)
            {
                if (!existing.TryGetValue(input.Key, out var entity))
                {
                    entity = new ProjectTypeNotificationTemplate
                    {
                        ProjectTypeId = request.ProjectTypeId,
                        Key = input.Key
                    };
                    uow.ProjectTypeNotificationTemplates.Add(entity); // TenantId stamped by the tenant integrity interceptor
                }

                entity.TemplateText = input.Text?.Trim() ?? string.Empty;
                // Deposit follow-ups only supply the payment popup's default text: always on, recipients chosen there.
                var textOnly = ScheduleNotificationPlan.DepositKeys.Contains(input.Key);
                entity.Active = textOnly || input.Active;
                entity.SendToMother = textOnly || input.SendToMother;
                entity.SendToFather = textOnly || input.SendToFather;

                // Lead time exists for the appointment reminder only; other keys never store one.
                var hours = input.Key == NotificationTemplateKeys.ScheduleReminder ? input.SendHoursToEvent : null;
                if (entity.SendHoursToEvent != hours)
                    reminderHoursChanged |= input.Key == NotificationTemplateKeys.ScheduleReminder;
                entity.SendHoursToEvent = hours;
            }

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success || !reminderHoursChanged)
                return saved;

            await RescheduleQueuedRemindersAsync(request.ProjectTypeId, txCt);
            return await uow.SaveChangesAsync(txCt);
        }, ct);
    }

    /// <summary>
    /// Reminders already waiting in the queue for this project type were timed with the old lead time;
    /// move them to the new one (the worker would otherwise only notice once the old time arrives).
    /// </summary>
    private async Task RescheduleQueuedRemindersAsync(long projectTypeId, CancellationToken ct)
    {
        var effective = await uow.NotificationTemplates.AsNoTracking()
            .Where(x => x.Key == NotificationTemplateKeys.ScheduleReminder)
            .OrderBy(x => x.Priority).ThenBy(x => x.Id)
            .FirstOrDefaultAsync(ct);
        if (effective == null)
            return;
        await uow.ApplyProjectTypeOverrideAsync(effective, [projectTypeId], ct);

        var pending = await uow.NotificationSchedules
            .Where(n => n.EntityName == nameof(Schedule) && n.Template.Key == NotificationTemplateKeys.ScheduleReminder
                && n.SentAt == null && !n.Canceled)
            .Join(uow.Schedules.Where(s => s.PhotoTopicId == projectTypeId && !s.IsCanceled),
                n => n.EntityId, s => s.Id, (n, s) => new { Row = n, s.Date, s.Time })
            .ToListAsync(ct);

        var now = DateTime.Now;
        foreach (var item in pending)
        {
            var eventTime = item.Date.ToMiladi().Date.Add(item.Time ?? new TimeSpan(9, 0, 0));
            if (eventTime > now)
                item.Row.SendAt = NotificationSchedule.ReminderTime(eventTime, effective.SendHoursToEvent);
        }
    }
}
