namespace Studio.Application.Features.ProjectWorker.Command.DeleteWorkerFile;

public record DeleteProjectFileCommand(long ProjectFileId) : IRequest<Result>;
