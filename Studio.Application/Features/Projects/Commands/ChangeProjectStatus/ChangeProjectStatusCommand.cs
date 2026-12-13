namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

public record ChangeProjectStatusCommand(
long Id,
long StatusId,
// From /Project/PrepareStatusTransition; only needed when the target status asks to confirm execution activities.
string TransitionToken = null,
List<Features.Execution.ActivityConfirmationDto> ActivityConfirmations = null
) : IRequest<Result>;
