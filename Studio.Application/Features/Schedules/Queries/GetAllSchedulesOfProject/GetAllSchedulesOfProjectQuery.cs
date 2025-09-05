namespace Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

public class GetAllSchedulesOfProjectQuery : IRequest<List<SchedulesOfProjectViewModel>>
{
    public long? ProjectId { get; set; }
    public long? ScheduleId { get; set; }
}
