using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

public class UpdateScheduleCommandHandler(IStudioUnitOfWork uow)
: IRequestHandler<UpdateScheduleCommand, Result<Guid>>
{

    public async Task<Result<Guid>> Handle(UpdateScheduleCommand request, CancellationToken cancellationToken = default)
    {
        var persianDate = new PersianDate(request.Date);
        if (request.Time.TotalSeconds > 0)
        {
            var isReservedQuery = uow.Schedules
                .Where(x =>
                    x.Id != request.Id &&
                    x.Time == request.Time &&
                    x.Date == persianDate.Date);
            if (request.LocationId.HasValue)
            {
                isReservedQuery = isReservedQuery.Where(x => x.LocationId == request.LocationId);
            }
            var isReserved = await isReservedQuery.AnyAsync(cancellationToken);
            if (isReserved)
            {
                return Result<Guid>.Failed("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
            }
        }
        var schedule = await uow.Schedules.SingleAsync(x => x.Id == request.Id, cancellationToken);
        schedule.Date = persianDate.Date;
        schedule.MiladiDate = persianDate.MiladiDate.Value;
        schedule.Description = request.Desc;
        schedule.Duration = request.Duration;
        schedule.FamilyId = request.FamilyId;
        schedule.LocationId = request.LocationId;
        schedule.PhotographerId = request.PhotographerId;
        schedule.PhotoTopicId = request.PhotoTopicId.Value;
        schedule.Time = request.Time;
        schedule.ProjectId = request.ProjectId;
        uow.Schedules.Update(schedule);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return Result<Guid>.Failed(result.Message);

        return Result<Guid>.Ok(schedule.Id);
    }
}
