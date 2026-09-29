using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Events;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

public class CancelScheduleCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher,
    ICurrentUserService currentUserService
) : IRequestHandler<CancelScheduleCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CancelScheduleCommand request, CancellationToken ct)
    {
        var schedule = await uow.Schedules
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(ct);

        if (schedule == null)
        {
            return Result<long>.Failed("نوبتی با این شناسه یافت نشد");
        }

        if (request.IsCanceled && schedule.IsCanceled)
        {
            return Result<long>.Failed("این نوبت قبلاً لغو شده");
        }

        if (request.IsCanceled && !request.CancelReasonId.HasValue)
        {
            return Result<long>.Failed("لطفاً ابتدا علت لغو را مشخص کنید");
        }

        schedule.CancelCauseId = request.CancelReasonId;
        schedule.CancelDesc = request.Desc;
        schedule.IsCanceled = request.IsCanceled;
        schedule.CancelTime = DateTime.Now;
        schedule.CanceledById = currentUserService.UserId;

        uow.Schedules.Update(schedule);

        var familyTitle = await uow.Schedules
            .Where(x => x.Id == request.Id)
            .Select(x => x.Family.Title)
            .SingleOrDefaultAsync(ct);

        schedule.AddDomainEvent(new CancelScheduleEvent
        {
            ScheduleId = schedule.Id,
            CancelReasonId = request.CancelReasonId,
            Date = schedule.Date,
            Time = schedule.Time?.ToTime(),
            FamilyTitle = familyTitle
        });

        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            schedule.ClearDomainEvents();
            return Result<long>.Failed(result.Message);
        }

        await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
        schedule.ClearDomainEvents();

        return Result<long>.Ok(schedule.Id);
    }
}
