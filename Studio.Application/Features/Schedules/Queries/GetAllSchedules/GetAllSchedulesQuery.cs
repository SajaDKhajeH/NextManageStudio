namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class GetAllSchedulesQuery : IRequest<List<SchedulesViewModel>>
{
    public DateTime Date { get; set; }
}