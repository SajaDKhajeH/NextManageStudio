namespace Studio.Application.Features.Users.Queries.GetWorkerSteps
{
    public record GetWorkerStepsQuery() : IRequest<Result<List<GetWorkerStepsDto>>>;
}
