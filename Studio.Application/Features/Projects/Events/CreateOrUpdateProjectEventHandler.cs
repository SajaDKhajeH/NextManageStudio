using Studio.Application.Common.Interfaces;
using Studio.Application.Constants;
using Studio.Application.Features.NotificationTemplates;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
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

//internal sealed class CreateScheduleEventHandler : INotificationHandler<CreateScheduleEvent>
//{
//    private readonly ISmsSender _smsSender;
//    private readonly IStudioUnitOfWork _uow;
//    private readonly ICurrentTenantService _currentTenantService;

//    public CreateScheduleEventHandler(
//        ISmsSender smsSender,
//        IStudioUnitOfWork uow,
//        ICurrentTenantService currentTenantService)
//    {
//        _smsSender = smsSender;
//        _uow = uow;
//        _currentTenantService = currentTenantService;
//    }

//    public async Task Handle(CreateScheduleEvent notification, CancellationToken ct)
//    {
//        var projectTypeIds = await _uow.GetProjectTypeIdsAsync(notification.ScheduleId, null, ct);

//        if (notification.IsTimeChangeEvent)
//        {
//            #region Schedule time change
//            var timeChangedNotify = await _uow.ResolveNotificationTemplateAsync(ScheduleReminder.ScheduleTimeChangedKey, projectTypeIds, onlyActive: false, ct);

//            if (timeChangedNotify?.Active ?? false)
//            {
//                string text = ScheduleNotify.GenerateTextForReserv(
//                    timeChangedNotify.TemplateText,
//                    notification.TopicTitle,
//                    notification.FamilyTitle,
//                    notification.Date,
//                    notification.Time
//                );

//                if (timeChangedNotify.SendSms)
//                {
//                    if (timeChangedNotify.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
//                    {
//                        await SendSmsAsync(
//                            notification.FatherMobile,
//                            notification.FatherId.Value,
//                            text,
//                            timeChangedNotify.Id,
//                            notification.ScheduleId,
//                            ct);
//                    }

//                    if (timeChangedNotify.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
//                    {
//                        await SendSmsAsync(
//                            notification.MotherMobile,
//                            notification.MotherId.Value,
//                            text,
//                            timeChangedNotify.Id,
//                            notification.ScheduleId,
//                            ct);
//                    }
//                }
//            }
//            #endregion
//        }
//        else
//        {
//            #region Insert schedule
//            if (notification.IsReserv)
//            {
//                var afterReservSchedule = await _uow.ResolveNotificationTemplateAsync(ScheduleNotify.AfterReservScheduleKey, projectTypeIds, onlyActive: false, ct);

//                if (afterReservSchedule == null || !afterReservSchedule.Active)
//                {
//                    return;
//                }

//                string text = ScheduleNotify.GenerateTextForReserv(
//                    afterReservSchedule.TemplateText,
//                    notification.TopicTitle,
//                    notification.FamilyTitle,
//                    notification.Date,
//                    notification.Time
//                );

//                if (afterReservSchedule.SendSms)
//                {
//                    if (afterReservSchedule.SendToFather && notification.FatherId.HasValue && notification.FatherMobile.IsValidMobile())
//                    {
//                        await SendSmsAsync(
//                            notification.FatherMobile,
//                            notification.FatherId.Value,
//                            text,
//                            afterReservSchedule.Id,
//                            notification.ScheduleId,
//                            ct);
//                    }

//                    if (afterReservSchedule.SendToMother && notification.MotherId.HasValue && notification.MotherMobile.IsValidMobile())
//                    {
//                        await SendSmsAsync(
//                            notification.MotherMobile,
//                            notification.MotherId.Value,
//                            text,
//                            afterReservSchedule.Id,
//                            notification.ScheduleId,
//                            ct);
//                    }
//                }
//            }
//            else
//            {
//                var reminder = await GetNotificationScheduleAsync(notification, projectTypeIds, ct);
//                if (reminder != null)
//                {
//                    _uow.NotificationSchedules.Add(reminder);
//                    await _uow.SaveChangesAsync(ct);
//                }
//            }
//            #endregion
//        }

//    }
//    private async Task<NotificationSchedule> GetNotificationScheduleAsync(
//        CreateScheduleEvent schedule,
//        IReadOnlyCollection<long> projectTypeIds,
//        CancellationToken ct)
//    {
//        var notificationTemplate = await _uow.ResolveNotificationTemplateAsync(NotificationTemplateKeys.ScheduleReminder, projectTypeIds, onlyActive: true, ct);

//        if (notificationTemplate == null)
//        {
//            return null;
//        }
//        var d = schedule.Date.ToMiladi();
//        var t = TimeSpan.Parse(schedule.Time ?? "09:00");
//        var scheduleTime = new DateTime(d.Year, d.Month, d.Day, t.Hours, t.Minutes, t.Seconds);

//        return new NotificationSchedule
//            (
//                nameof(Schedule),
//                schedule.ScheduleId,
//                NotificationSchedule.ReminderTime(scheduleTime, notificationTemplate.SendHoursToEvent),
//                notificationTemplate.Id
//            );
//    }
//    private async Task SendSmsAsync(string mobile,
//        long personId,
//        string text,
//        long templateId,
//        long scheduleId,
//        CancellationToken ct)
//    {
//        var notif = Domain.Entities.Notification.ForCancelSchedule
//        (
//            tenantId: _currentTenantService.CurrentTenant.TenantId,
//            mobile: mobile,
//            text: text,
//            personId: personId,
//            scheduleId: scheduleId,
//            templateId: templateId
//        );
//        _uow.Notifications.Add(notif);

//        var notifSaveRes = await _uow.SaveChangesAsync(ct);
//        if (notifSaveRes.Success)
//        {
//            var sendSMSRes = await _smsSender.SendSmsAsync(notif.TenantId, mobile, text, ct);
//            if (sendSMSRes.Success)
//            {
//                var data = sendSMSRes.Data;
//                notif.SetSuccess(data.MessageId, data.Cost);
//            }
//            else
//            {
//                notif.SetFailed(sendSMSRes.Message);
//            }
//            await _uow.SaveChangesAsync(ct);
//        }
//    }
//}