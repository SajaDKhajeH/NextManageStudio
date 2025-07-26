namespace Studio.Application.Features.Schedules.Queries.GetAllSchedulesOfProject;

public class GetAllSchedulesOfProjectQuery : IRequest<List<SchedulesOfProjectViewModel>>
{
    public Guid? ProjectId { get; set; }
    public Guid? ScheduleId { get; set; }
}
