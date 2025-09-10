namespace Studio.Application.Features.ProjectWorker.Command.CreateWorkerDesc;

public sealed record CreateWorkerDescCommand(long ProjectId, string Desc) : IRequest<Result>;

