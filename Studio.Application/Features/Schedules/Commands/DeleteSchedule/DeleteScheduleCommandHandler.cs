using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

public class DeleteScheduleCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService,
    ICurrentUserService currentUserService, IScheduleNotifications appointmentNotifications) : IRequestHandler<DeleteScheduleCommand, Result<DeleteCommandDto>>
{
    public async Task<Result<DeleteCommandDto>> Handle(DeleteScheduleCommand request, CancellationToken ct)
    {
        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);
            var schedule = await uow.Schedules.FirstOrDefaultAsync(x => x.Id == request.Id, txCt);
            if (schedule == null)
                return Result<DeleteCommandDto>.Failed("Schedule not found.");

            var before = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            uow.Schedules.Remove(schedule);

            var reminderNotifs = await uow.NotificationSchedules
                .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == request.Id
                    && x.Template.Key == NotificationTemplateKeys.ScheduleReminder
                    && x.SentAt == null && !x.Canceled)
                .ToListAsync(txCt);
            foreach (var reminder in reminderNotifs)
            {
                reminder.Canceled = true;
                reminder.CanceledById = currentUserService.UserId;
                reminder.CanceledTime = DateTime.UtcNow;
            }

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved.Failed<DeleteCommandDto>();
            var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            await appointmentNotifications.StageAsync(before, after, operationId, txCt);
            saved = await uow.SaveChangesAsync(txCt);
            return saved.Success
                ? Result<DeleteCommandDto>.Ok(new DeleteCommandDto(IsConfirmationNeeded: false))
                : saved.Failed<DeleteCommandDto>();
        }, ct);
    }
}
