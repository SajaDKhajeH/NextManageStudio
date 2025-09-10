namespace Studio.Application.Features.Schedules.Commands.CancelSchedule;

public record CancelScheduleCommand(
long Id,
bool IsCanceled,
string Desc,
long? CancelReasonId
) : IRequest<Result<long>>;