namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommand : IRequest<Result<Guid>>
{
    public string Date { get; set; }
    public TimeSpan Time { get; set; }
    public int Duration { get; set; }
    public string Desc { get; set; }
    public Guid FamilyId { get; set; }
    public Guid? PhotographerId { get; set; }
    public Guid? LocationId { get; set; }
    public Guid? PhotoTopicId { get; set; }
    public Guid? ProjectId { get; set; }
}
