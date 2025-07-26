namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

public class CancelScheduleCommandHandler(IStudioUnitOfWork uow) : IRequestHandler<CancelScheduleCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CancelScheduleCommand request, CancellationToken cancellationToken)
    {
        var schedule = await uow.Schedules
                .Where
                (x =>
                    x.Id == request.Id
                ).SingleOrDefaultAsync(cancellationToken);

        if (schedule == null)
        {
            return Result<Guid>.Failed("نوبتی با این شناسه یافت نشد");
        }

        if (request.IsCanceled && schedule.IsCanceled)
        {
            return Result<Guid>.Failed("این نوبت قبلاً لغو شده");
        }

        if (request.IsCanceled && !request.CancelReasonId.HasValue)
        {
            return Result<Guid>.Failed("لطفاً ابتدا علت لغو را مشخص کنید");
        }

        schedule.CancelCauseId = request.CancelReasonId;
        schedule.CancelDesc = request.Desc;
        schedule.IsCanceled = request.IsCanceled;

        uow.Schedules.Update(schedule);

        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
        {
            return Result<Guid>.Failed(result.Message);
        }
        return Result<Guid>.Ok(schedule.Id);
    }
}
