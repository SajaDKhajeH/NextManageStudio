namespace Studio.Application.Features.Tags.Tags.Commands.DeleteTag;

public record DeleteTagCommand(long Id) : IRequest<Result>;
