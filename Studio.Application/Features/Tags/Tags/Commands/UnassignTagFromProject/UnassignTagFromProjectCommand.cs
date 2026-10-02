namespace Studio.Application.Features.Tags.Tags.Commands.UnassignTagFromProject;

public record UnassignTagFromProjectCommand(
    long ProjectId,
    long TagId
) : IRequest<Result>;
