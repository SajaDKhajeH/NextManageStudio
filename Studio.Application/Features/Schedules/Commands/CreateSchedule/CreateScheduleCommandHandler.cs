using Studio.Application.Features.Schedules.Events;
using Studio.Domain.Entities;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommandHandler(
    IStudioUnitOfWork uow,
    IDomainEventDispatcher domainEventDispatcher
) : IRequestHandler<CreateScheduleCommand, Result<long>>
{

    public async Task<Result<long>> Handle(CreateScheduleCommand request, CancellationToken ct)
    {
        var persianDate = new PersianDate(request.Date);
        if (request.Time.HasValue)
        {
            var isReservedQuery = uow.Schedules
                .Where(x => !x.IsCanceled)
                .Where(x => x.Date == persianDate.Date)
                .Where(x => x.Time == request.Time);
            if (request.LocationId.HasValue)
            {
                isReservedQuery = isReservedQuery.Where(x => x.LocationId == request.LocationId);
            }
            var isReserved = await isReservedQuery.AnyAsync(ct);
            if (isReserved)
            {
                return Result<long>.Failed("این تاریخ و ساعت برای خانواده ای دیگری رزرو شده است");
            }
        }

        var schedule = new Schedule
        {
            Date = persianDate.Date,
            MiladiDate = persianDate.MiladiDate.Value,
            Description = request.Desc,
            Duration = request.Duration,
            FamilyId = request.FamilyId,
            LocationId = request.LocationId,
            PhotoTopicId = request.PhotoTopicId.Value,
            Time = request.Time,
            ProjectId = request.ProjectId
        };
        uow.Schedules.Add(schedule);

        var family = await uow.Families
            .Where(x => x.Id == request.FamilyId)
            .Select(x => new
            {
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile,
                x.FatherId,
                x.MotherId
            }).SingleOrDefaultAsync(ct);



        var result = await uow.SaveChangesAsync(ct);
        if (!result.Success)
        {
            return Result<long>.Failed(result.Message);
        }

        schedule.AddDomainEvent(new CreateScheduleEvent
        {
            ScheduleId = schedule.Id,
            Date = schedule.Date,
            Time = schedule.Time?.ToTime(),
            FamilyTitle = family.Title,
            FatherMobile = family.FatherMobile,
            MotherMobile = family.MotherMobile,
            MotherId = family.MotherId,
            FatherId = family.FatherId,
            IsTimeChangeEvent = false
        });

        await domainEventDispatcher.DispatchEventsAsync(schedule.DomainEvents, ct);
        schedule.ClearDomainEvents();

        return Result<long>.Ok(schedule.Id);
    }
}
