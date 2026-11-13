using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Events;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

/// <summary>
/// Cancels a schedule (<c>IsCanceled = true</c>) or restores a cancelled one (<c>IsCanceled = false</c>).
/// APP-200: restoring moves the schedule back into its slot, so it runs under the day's booking lock with the same
/// availability rules as booking; only a real cancel raises the cancel event (SMS + reminder removal).
/// </summary>
public class CancelScheduleCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentUserService currentUserService
) : IRequestHandler<CancelScheduleCommand, Result<long>>
{
    public Task<Result<long>> Handle(CancelScheduleCommand request, CancellationToken ct)
        => request.IsCanceled ? CancelAsync(request, ct) : RestoreAsync(request, ct);

    private async Task<Result<long>> CancelAsync(CancelScheduleCommand request, CancellationToken ct)
    {
        if (!request.CancelReasonId.HasValue)
        {
            return Result<long>.Invalid("لطفاً ابتدا علت لغو را مشخص کنید");
        }

        var loaded = await LoadAsync(request.Id, ct);
        if (loaded == null)
        {
            return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");
        }
        var schedule = loaded.Schedule;

        if (schedule.IsCanceled)
        {
            return Result<long>.Conflict("این نوبت قبلاً لغو شده");
        }

        schedule.CancelCauseId = request.CancelReasonId;
        schedule.CancelDesc = request.Desc;
        schedule.IsCanceled = true;
        schedule.CancelTime = DateTime.Now; // local, like the SMS worker; Excel and SMS texts show it as local time
        schedule.CanceledById = currentUserService.UserId;

        schedule.AddDomainEvent(new CancelScheduleEvent
        {
            ScheduleId = schedule.Id,
            CancelReasonId = request.CancelReasonId,
            Date = schedule.Date,
            Time = schedule.Time?.ToTime(),
            FamilyTitle = loaded.FamilyTitle
        });

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            schedule.ClearDomainEvents();
            return result.Failed<long>();
        }

        await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
        schedule.ClearDomainEvents();

        return Result<long>.Ok(schedule.Id);
    }

    private async Task<Result<long>> RestoreAsync(CancelScheduleCommand request, CancellationToken ct)
    {
        Loaded loaded = null;
        var restored = await uow.ExecuteInTransactionAsync(async txCt =>
        {
            var target = await uow.Schedules.AsNoTracking()
                .Where(x => x.Id == request.Id)
                .Select(x => new { x.TenantId, x.Date })
                .SingleOrDefaultAsync(txCt);
            if (target == null)
            {
                return Result<long>.NotFound("نوبتی با این شناسه یافت نشد");
            }

            // Same lock as booking/rescheduling for this day, then re-read the schedule under it.
            await uow.AcquireExclusiveLockAsync(ScheduleBookingLock.For(target.TenantId, target.Date), txCt);

            loaded = await LoadAsync(request.Id, txCt);
            var schedule = loaded.Schedule;
            if (!schedule.IsCanceled)
            {
                return Result<long>.Conflict("این نوبت لغو نشده است");
            }

            if (schedule.Time.HasValue && schedule.EndTime.HasValue)
            {
                var slotTaken = await uow.Schedules.IsSlotTakenAsync(
                    schedule.Date, schedule.Time.Value, schedule.EndTime.Value, schedule.HallId, txCt,
                    excludeScheduleId: schedule.Id);
                if (slotTaken)
                {
                    return Result<long>.Conflict("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
                }

                var familyHasOverlap = await uow.Schedules.FamilyHasOverlapAsync(
                    schedule.Date, schedule.Time.Value, schedule.EndTime.Value, schedule.FamilyId, txCt,
                    excludeScheduleId: schedule.Id);
                if (familyHasOverlap)
                {
                    return Result<long>.Conflict("برای این خانواده در این بازه زمانی، نوبت دیگری ثبت شده!");
                }
            }

            schedule.IsCanceled = false;
            schedule.CancelCauseId = null;
            schedule.CancelDesc = null;
            schedule.CancelTime = null;
            schedule.CanceledById = null;

            var saved = await uow.SaveChangesAsync(txCt);
            return saved.Success ? Result<long>.Ok(schedule.Id) : saved.Failed<long>();
        }, ct);

        if (!restored.Success)
        {
            return restored;
        }

        // After commit: re-create the reminder the cancel removed (IsReserv = false, no time change → reminder only,
        // no SMS). The cancel event is NOT raised on a restore any more.
        var restoredSchedule = loaded.Schedule;
        restoredSchedule.AddDomainEvent(new CreateScheduleEvent
        {
            ScheduleId = restoredSchedule.Id,
            TopicTitle = loaded.TopicTitle,
            Date = restoredSchedule.Date,
            Time = restoredSchedule.Time?.ToTime(),
            FamilyTitle = loaded.FamilyTitle
        });
        await domainEventDispatcher.DispatchEventsAsync(restoredSchedule.DomainEvents, ct);
        restoredSchedule.ClearDomainEvents();

        return restored;
    }

    private async Task<Loaded> LoadAsync(long id, CancellationToken ct)
        => await uow.Schedules
            .Where(x => x.Id == id)
            .Select(x => new Loaded(x, x.Family.Title, x.PhotoTopic.Title))
            .SingleOrDefaultAsync(ct);

    private sealed record Loaded(Domain.Entities.Schedule Schedule, string FamilyTitle, string TopicTitle);
}
