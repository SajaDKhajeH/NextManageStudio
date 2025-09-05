namespace Studio.Application.Features.Projects.Commands.FailedProject;

public record FailedProjectCommand(
long Id,
bool IsFailed,
string Desc,
long? FailedReasonId
) : IRequest<Result>;
