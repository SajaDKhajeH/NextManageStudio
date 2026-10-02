using Studio.Domain.Enums;

namespace Studio.Application.Features.Tags.TagGroups.Commands.CreateTagGroup;

public record CreateTagGroupCommand(
    string Title,
    string Color,
    short Priority,
    TagGroupTypes TagGroupType
) : IRequest<Result<long>>;