using Studio.Domain.Entities;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<CreateScheduleCommand, Result<Guid>>
{

    public async Task<Result<Guid>> Handle(CreateScheduleCommand request, CancellationToken cancellationToken = default)
    {
        var persianDate = new PersianDate(request.Date);
        if (request.Time.TotalSeconds > 0)
        {
            var isReservedQuery = uow.Schedules
                .Where(x => x.Time == request.Time && x.Date == persianDate.Date);
            if (request.LocationId.HasValue)
            {
                isReservedQuery = isReservedQuery.Where(x => x.LocationId == request.LocationId);
            }
            var isReserved = await isReservedQuery.AnyAsync();
            if (isReserved)
            {
                return Result<Guid>.Failed("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
            }
        }
        #region Logic
        /*
         if @TurnDate is not null and 
	   @TurnTime is not null and
	   exists(select 1 from dbo.Vi_Request 
				WHERE @TurnTime>'00:00' and 
					  [R_TurnTime]=@TurnTime and 
					  [R_TurnDate]=@TurnDate and 
					  (@LocationId IS NULL OR R_Location=@LocationId)
					)--کنسل نشده باشه و همینطور تحویل نشده باشه
		begin
			set @Message=N'این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است'
			set @HasError=1
			return 0
		end	
         */
        #endregion
        var schedule = new Schedule
        {
            Date = persianDate.Date,
            MiladiDate = persianDate.MiladiDate.Value,
            Description = request.Desc,
            Duration = request.Duration,
            FamilyId = request.FamilyId,
            LocationId = request.LocationId,
            PhotographerId = request.PhotographerId,
            PhotoTopicId = request.PhotoTopicId.Value,
            Time = request.Time,
            ProjectId = request.ProjectId
            //ScheduleStep = Domain.Enums.ScheduleSteps.Unknown
        };
        await uow.Schedules.AddAsync(schedule, cancellationToken);
        var result = await uow.SaveChangesAsync(cancellationToken);
        if (!result.Success)
            return Result<Guid>.Failed(result.Message);

        //TODO::
        //EXEC dbo.usp_SendSMS_WhenRezervTurn @RersultId
        return Result<Guid>.Ok(schedule.Id);
    }
}
