namespace Studio.Application.Features.Projects.Commands.DeleteProject;

public record DeleteProjectCommand(long Id) : IRequest<Result>;
