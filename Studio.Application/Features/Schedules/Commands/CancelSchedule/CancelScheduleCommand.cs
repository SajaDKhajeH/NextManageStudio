namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

public record CancelScheduleCommand(
Guid Id,
bool IsCanceled,
string Desc,
Guid? CancelReasonId
) : IRequest<Result<Guid>>;