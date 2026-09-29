namespace Studio.Application.Features.Tags.TagGroups.Commands.DeleteTagGroup;

public record DeleteTagGroupCommand(long Id) : IRequest<Result>;
