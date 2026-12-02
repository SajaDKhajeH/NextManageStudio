namespace Studio.Application.Features.Schedules.Queries.GetAppointments;

public record GetAppointmentsQuery(string Date) : IRequest<Result<List<GetAppointmentsDto>>>;

