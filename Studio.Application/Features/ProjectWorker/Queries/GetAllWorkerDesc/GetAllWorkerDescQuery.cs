namespace Studio.Application.Features.ProjectWorker.Queries.GetAllWorkerDesc;

public sealed record GetAllWorkerDescQuery(long ProjectId) : IRequest<Result<List<GetAllWorkerDescDto>>>;
