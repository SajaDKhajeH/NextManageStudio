namespace Studio.Application.Features.Projects.Commands.FailedProject;

public record FailedProjectCommand(
Guid Id,
bool IsFailed,
string Desc,
Guid? FailedReasonId
) : IRequest<Result>;
