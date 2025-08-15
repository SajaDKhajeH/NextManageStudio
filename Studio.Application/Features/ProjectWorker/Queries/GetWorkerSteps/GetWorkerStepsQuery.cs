using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

public class GetWorkerStepsQuery : IRequest<Result<List<GetWorkerStepsDto>>>
{
    public CheckListCategories? Category { get; set; }
}
