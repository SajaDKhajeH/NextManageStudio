namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public record GetScheduleDepositStateQuery(long Id) : IRequest<Result<GetScheduleDepositStateDto>>;
