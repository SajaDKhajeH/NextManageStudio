namespace Studio.Application.Features.Schedules.Commands.CancelScheduleDepositNotif;

public record CancelScheduleDepositNotifCommand(long Id) : IRequest<Result>;
