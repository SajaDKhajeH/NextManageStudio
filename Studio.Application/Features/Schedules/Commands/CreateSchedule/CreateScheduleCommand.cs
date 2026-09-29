namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommand : IRequest<Result<long>>
{
    public string Date { get; set; }
    public TimeSpan? Time { get; set; }
    public int Duration { get; set; }
    public string Desc { get; set; }
    public long FamilyId { get; set; }
    public long? LocationId { get; set; }
    public long? HallId { get; set; }
    public long? PhotoTopicId { get; set; }
    public long? ProjectId { get; set; }
    public bool RequiredGetDeposit { get; set; }
}
