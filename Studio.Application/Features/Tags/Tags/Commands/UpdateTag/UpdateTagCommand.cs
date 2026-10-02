namespace Studio.Application.Features.Tags.Tags.Commands.UpdateTag;

public record UpdateTagCommand(
    long Id,
    string Title,
    short Priority,
    long GroupId
) : IRequest<Result>;
