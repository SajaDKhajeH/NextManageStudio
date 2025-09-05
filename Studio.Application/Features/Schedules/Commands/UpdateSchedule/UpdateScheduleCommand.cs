using Studio.Application.Features.Schedules.Commands.CreateSchedule;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

public class UpdateScheduleCommand : CreateScheduleCommand
{
    public long Id { get; set; }
}
