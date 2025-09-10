namespace Studio.Application.Features.ProjectStatuses.Commands.DeleteProjectStatus;

public record DeleteProjectStatusCommand(long Id) : IRequest<Result>;
