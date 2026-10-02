using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetAppointments;

public class GetAppointmentsHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetAppointmentsQuery, Result<List<GetAppointmentsDto>>>
{
    public async Task<Result<List<GetAppointmentsDto>>> Handle(GetAppointmentsQuery request,
        CancellationToken ct)
    {
        var dbSchedules = await uow.Schedules
            .AsNoTracking()
            .Where(x => x.Date == request.Date)
            .Where(x => x.IsCanceled == false)
            .Select(x => new
            {
                x.Time,
                x.Duration
            }).ToListAsync(ct);

        var schedules = dbSchedules.Select(x => new GetAppointmentsDto
        {
            DurationMinutes = x.Duration,
            Time = x.Time.ToTime()
        }).ToList();

        return Result<List<GetAppointmentsDto>>.Ok(schedules);
    }
}