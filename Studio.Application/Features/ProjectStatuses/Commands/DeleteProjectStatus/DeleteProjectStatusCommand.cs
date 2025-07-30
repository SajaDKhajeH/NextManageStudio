namespace Studio.Application.Features.ProjectStatuses.Commands.DeleteProjectStatus;

public record DeleteProjectStatusCommand(Guid Id) : IRequest<Result>;
