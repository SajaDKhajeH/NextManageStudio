namespace Studio.Application.Features.Tags.Tags.Commands.CreateTag;

public record CreateTagCommand(
    string Title,
    short Priority,
    long GroupId
) : IRequest<Result<long>>;
