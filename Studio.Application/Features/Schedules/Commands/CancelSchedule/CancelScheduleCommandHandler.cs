using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Events;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

public class CancelScheduleCommandHandler(IStudioUnitOfWork uow, IDomainEventDispatcher domainEventDispatcher) : IRequestHandler<CancelScheduleCommand, Result<long>>
{
    public async Task<Result<long>> Handle(CancelScheduleCommand request, CancellationToken cancellationToken)
    {
        var schedule = await uow.Schedules
                .Where(x => x.Id == request.Id)
                .SingleOrDefaultAsync(cancellationToken);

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

        uow.Schedules.Update(schedule);

        var familyTitle = await uow.Schedules
            .Where(x => x.Id == request.Id)
            .Select(x => x.Family.Title)
            .SingleOrDefaultAsync(cancellationToken);

        schedule.AddDomainEvent(new CancelScheduleEvent
        {
            CancelReasonId = request.CancelReasonId,
            Date = schedule.Date,
            Time = schedule.Time?.ToTime(),
            FamilyTitle = familyTitle
        });

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            schedule.ClearDomainEvents();
            return Result<long>.Failed(result.Message);
        }

        await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents);
        schedule.ClearDomainEvents();

        return Result<long>.Ok(schedule.Id);
    }
}
