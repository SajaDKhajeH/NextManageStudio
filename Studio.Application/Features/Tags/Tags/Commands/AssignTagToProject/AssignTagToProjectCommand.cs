namespace Studio.Application.Features.Tags.Tags.Commands.AssignTagToProject;

public record AssignTagToProjectCommand(
    long ProjectId,
    long TagId
) : IRequest<Result>;
