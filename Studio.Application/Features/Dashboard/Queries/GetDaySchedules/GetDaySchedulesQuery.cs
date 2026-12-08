using Studio.Application.Dtos;
using Studio.Application.Features.ShiftSchedules.Dtos;
using Studio.Application.Features.ShiftSchedules.Queries;
using Studio.Application.Mappers;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Dashboard.Queries.GetDaySchedules;

public class DayScheduleDto
{
    public List<DayScheduleItemDto> Days { get; set; }
    public WorkDayScheduleDto ShiftInfo { get; set; }
}

public class DayScheduleItemDto
{
    public long Id { get; set; }
    public ItemComboBoxDto Family { get; set; }
    public ItemComboBoxDto ProjectType { get; set; }
    public string Time { get; set; }
    public int Duration { get; set; }
    public string Description { get; set; }
    public long? ProjectId { get; set; }
    public long PhotoTopicId { get; set; }
    public ItemComboBoxDto Hall { get; set; }
    public long? PhotographerId { get; set; }
    public decimal ScheduleDepositPaidPrice { get; set; }
    public bool RequiredGetDeposit { get; set; }
    public long? BookingMethodId { get; set; }
    public int? MinimumPhotoCount { get; set; }
}

public record GetDaySchedulesQuery(long HallId, string Date) : IRequest<Result<DayScheduleDto>>;

public class GetDaySchedulesQueryHandler(IStudioUnitOfWork uow, IMediator mediator)
    : IRequestHandler<GetDaySchedulesQuery, Result<DayScheduleDto>>
{
    public async Task<Result<DayScheduleDto>> Handle(GetDaySchedulesQuery request, CancellationToken ct)
    {
        var date = new PersianDate(request.Date);

        var targetFamilyIds = uow.Schedules
            .Where(x => !x.IsCanceled && x.HallId == request.HallId && x.Date == date.Date)
            .Select(x => x.FamilyId);

        var rows = await uow.Schedules
            .AsNoTracking()
            .Include(x => x.Transactions)
            .Where(x => !x.IsCanceled
                     && x.Date == date.Date
                     && targetFamilyIds.Contains(x.FamilyId))
            .OrderBy(x => x.Time)
            .Select(x => new
            {
                x.Id,
                FamilyTitle = x.Family.Title,
                ProjectType = x.PhotoTopic,
                x.RequiredGetDeposit,
                x.Time,
                x.Duration,
                x.Description,
                x.FamilyId,
                x.ProjectId,
                x.PhotoTopicId,
                x.HallId,
                Hall = x.Hall,
                x.SchedulerId,
                x.BookingMethodId,
                x.MinimumPhotoCount,
                ScheduleDepositPaidPrice = x.Transactions
                    .Where(t => t.PayRegard == PayRegards.ScheduleDeposit)
                    .Sum(t => (decimal?)t.BesPrice) ?? 0
            })
            .ToListAsync(ct);



        var days = rows.Select(x => new DayScheduleItemDto
        {
            Id = x.Id,
            Family = new ItemComboBoxDto
            {
                Id = x.FamilyId,
                Title = x.FamilyTitle
            },
            ProjectType = x.ProjectType.ToCombo(),
            Time = x.Time.HasValue ? x.Time.Value.ToString(@"hh\:mm") : null,
            Duration = x.Duration,
            Description = x.Description,
            ProjectId = x.ProjectId,
            PhotoTopicId = x.PhotoTopicId,
            Hall = x.Hall.ToCombo(),
            PhotographerId = x.SchedulerId,
            ScheduleDepositPaidPrice = x.ScheduleDepositPaidPrice,
            RequiredGetDeposit = x.RequiredGetDeposit,
            BookingMethodId = x.BookingMethodId,
            MinimumPhotoCount = x.MinimumPhotoCount
        }).ToList();


        var miladiDate = date.MiladiDate;

        var shiftQuery = new GetMonthScheduleQuery
        {
            HallId = request.HallId,
            MiladiDate = date.MiladiDate
        };
        var shiftRes = await mediator.Send(shiftQuery, ct);
        if (!shiftRes.Success)
        {
            return Result<DayScheduleDto>.Failed(shiftRes.Message);
        }

        var shiftInfo = shiftRes.Data.SingleOrDefault();

        var result = new DayScheduleDto
        {
            Days = days,
            ShiftInfo = shiftInfo
        };
        return Result<DayScheduleDto>.Ok(result);
    }
}
