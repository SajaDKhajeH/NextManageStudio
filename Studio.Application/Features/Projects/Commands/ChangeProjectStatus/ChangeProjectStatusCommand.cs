using Studio.Application.Features.ProjectReturns;

namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public record ChangeProjectStatusCommand(
long Id,
long StatusId,
// Needed when the new status comes before the present one.
ProjectReturnInput Return = null
) : IRequest<Result>;
