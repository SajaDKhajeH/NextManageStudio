namespace Studio.Application.Features.Schedules.Queries.GetAllSchedules;

public class GetAllSchedulesQuery : IRequest<List<SchedulesViewModel>>
{
    public long? Id { get; set; }
    public DateTime? Date { get; set; }
}