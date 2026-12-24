using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Events;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

/// <summary>
/// Cancels or restores a schedule and reconciles its linked appointment notifications in the same transaction.
/// Restoring also takes the day's booking lock and checks slot availability.
/// </summary>
public class CancelScheduleCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentUserService currentUserService,
    ICurrentTenantService tenantService,
    IScheduleNotifications appointmentNotifications
) : IRequestHandler<CancelScheduleCommand, Result<long>>
{
    public Task<Result<long>> Handle(CancelScheduleCommand request, CancellationToken ct)
        => request.IsCanceled ? CancelAsync(request, ct) : RestoreAsync(request, ct);

    private async Task<Result<long>> CancelAsync(CancelScheduleCommand request, CancellationToken ct)
    {
        if (!request.CancelReasonId.HasValue)
            return Result<long>.Invalid("لطفاً ابتدا علت لغو را مشخص کنید");

        var operationId = Guid.NewGuid();
        Loaded loaded = null;
        var result = await uow.ExecuteInTransactionAsync(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);
            loaded = await LoadAsync(request.Id, txCt);
            if (loaded == null)
                return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");
            var schedule = loaded.Schedule;
            if (schedule.IsCanceled)
                return Result<long>.Conflict("این نوبت قبلاً لغو شده");

            var before = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            schedule.CancelCauseId = request.CancelReasonId;
            schedule.CancelDesc = request.Desc;
            schedule.IsCanceled = true;
            schedule.CancelTime = DateTime.Now;
            schedule.CanceledById = currentUserService.UserId;
            var legacyReminders = await uow.NotificationSchedules
                .Where(x => x.EntityName == nameof(Schedule) && x.EntityId == schedule.Id
                    && x.TemplateKey == NotificationTemplateKeys.ScheduleReminder
                    && x.SentAt == null && !x.Canceled)
                .ToListAsync(txCt);
            foreach (var reminder in legacyReminders)
            {
                reminder.Canceled = true;
                reminder.CanceledById = currentUserService.UserId;
                reminder.CanceledTime = DateTime.UtcNow;
            }
            var cancelReasonTitle = await uow.Items
                .Where(x => x.Id == request.CancelReasonId)
                .Select(x => x.Title)
                .SingleOrDefaultAsync(ct);

            schedule.AddDomainEvent(new CancelScheduleEvent
            {
                ScheduleId = schedule.Id,
                PhotoTopicId = schedule.PhotoTopicId,
                Date = schedule.Date,
                Time = schedule.Time?.ToTime(),
                FamilyTitle = loaded.FamilyTitle,
                CancelReasonTitle = cancelReasonTitle,
                MotherId = loaded.MotherId,
                FatherId = loaded.FatherId,
                FatherMobile = loaded.FatherMobile,
                MotherMobile = loaded.MotherMobile,
                FamilyId = schedule.FamilyId
            });

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved.Failed<long>();
            var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            await appointmentNotifications.StageAsync(before, after, operationId, txCt);
            saved = await uow.SaveChangesAsync(txCt);
            return saved.Success ? Result<long>.Ok(schedule.Id) : saved.Failed<long>();
        }, ct);

        if (!result.Success)
        {
            loaded?.Schedule.ClearDomainEvents();
            return result;
        }
        await domainEventDispatcher.DispatchEventsAsync(loaded.Schedule.DomainEvents, ct);
        loaded.Schedule.ClearDomainEvents();
        return result;
    }

    private async Task<Result<long>> RestoreAsync(CancelScheduleCommand request, CancellationToken ct)
    {
        var operationId = Guid.NewGuid();
        return await uow.ExecuteInTransactionAsync(async txCt =>
        {
            await uow.AcquireExclusiveLockAsync(ScheduleNotificationLock.For(tenantService.CurrentTenant.TenantId), txCt);
            var target = await uow.Schedules.AsNoTracking()
                .Where(x => x.Id == request.Id)
                .Select(x => new { x.TenantId, x.Date })
                .SingleOrDefaultAsync(txCt);
            if (target == null)
                return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");

            await uow.AcquireExclusiveLockAsync(ScheduleBookingLock.For(target.TenantId, target.Date), txCt);
            var loaded = await LoadAsync(request.Id, txCt);
            if (loaded == null)
                return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");
            var schedule = loaded.Schedule;
            if (!schedule.IsCanceled)
                return Result<long>.Conflict("این نوبت لغو نشده است");

            if (schedule.Time.HasValue && schedule.EndTime.HasValue)
            {
                var slotTaken = await uow.Schedules.IsSlotTakenAsync(
                    schedule.Date, schedule.Time.Value, schedule.EndTime.Value, schedule.HallId, txCt,
                    excludeScheduleId: schedule.Id)
                    || await uow.IsSlotHeldAsync(schedule.Date, schedule.Time.Value, schedule.EndTime.Value, schedule.HallId, txCt);
                if (slotTaken)
                    return Result<long>.Conflict("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");

                var familyHasOverlap = await uow.Schedules.FamilyHasOverlapAsync(
                    schedule.Date, schedule.Time.Value, schedule.EndTime.Value, schedule.FamilyId, txCt,
                    excludeScheduleId: schedule.Id);
                if (familyHasOverlap)
                    return Result<long>.Conflict("برای این خانواده در این بازه زمانی، نوبت دیگری ثبت شده!");
            }

            var before = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            schedule.IsCanceled = false;
            schedule.CancelCauseId = null;
            schedule.CancelDesc = null;
            schedule.CancelTime = null;
            schedule.CanceledById = null;

            var saved = await uow.SaveChangesAsync(txCt);
            if (!saved.Success)
                return saved.Failed<long>();
            var after = await appointmentNotifications.CaptureSchedulesAsync([schedule.Id], txCt);
            await appointmentNotifications.StageAsync(before, after, operationId, txCt);
            saved = await uow.SaveChangesAsync(txCt);
            return saved.Success ? Result<long>.Ok(schedule.Id) : saved.Failed<long>();
        }, ct);
    }

    private async Task<Loaded> LoadAsync(long id, CancellationToken ct)
        => await uow.Schedules
            .Where(x => x.Id == id)
            .Select(x => new Loaded(x, 
                x.Family.Title,
                x.Family.FatherId,
                x.Family.Father.Mobile, 
                x.Family.MotherId,
                x.Family.Mother.Mobile))
            .SingleOrDefaultAsync(ct);

    private sealed record Loaded(Schedule Schedule, string FamilyTitle, long? FatherId, string FatherMobile, long? MotherId, string MotherMobile);
}
