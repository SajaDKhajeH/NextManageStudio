using Studio.Application.Features.Schedules.Commands.CreateSchedule;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

public class UpdateScheduleCommand : CreateScheduleCommand
{
    public Guid Id { get; set; }
}
