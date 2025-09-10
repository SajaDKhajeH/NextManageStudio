namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

public record DeleteScheduleCommand(long Id, bool? IsConfirmedSendNotif) : IRequest<Result<DeleteCommandDto>>;
