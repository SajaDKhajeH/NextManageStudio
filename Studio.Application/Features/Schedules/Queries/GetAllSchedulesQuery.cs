namespace Studio.Application.Features.Schedules.Queries;

public class GetAllSchedulesQuery : IRequest<List<SchedulesViewModel>>
{
    public DateTime Date { get; set; }
}
