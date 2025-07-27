namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public record ChangeProjectStatusCommand(
Guid Id,
Guid StatusId
) : IRequest<Result>;
