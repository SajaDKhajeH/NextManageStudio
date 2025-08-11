using Studio.Domain.Enums;

namespace Studio.Application.Features.Users.Queries.GetWorkerSteps
{
    public class GetWorkerStepsQuery : IRequest<Result<List<GetWorkerStepsDto>>>
    {
        public Pages? Page { get; set; }
    }
}
