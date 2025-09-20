namespace Studio.Application.Features.Projects.Commands.SubmitProject;

public record SubmitProjectCommand(long Id) : IRequest<Result>;