namespace Studio.Application.Features.Schedules.Commands.DeleteSchedule;

public record DeleteScheduleCommand(Guid Id, bool? IsConfirmedSendNotif) : IRequest<Result<DeleteCommandDto>>;
