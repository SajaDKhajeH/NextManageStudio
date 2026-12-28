namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public record ChangeProjectStatusCommand(
long Id,
long StatusId
) : IRequest<Result>;
