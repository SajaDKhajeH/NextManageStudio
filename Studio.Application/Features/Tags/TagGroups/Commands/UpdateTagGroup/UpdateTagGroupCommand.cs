using Studio.Domain.Enums;

namespace Studio.Application.Features.Tags.TagGroups.Commands.UpdateTagGroup;

public record UpdateTagGroupCommand(
    long Id,
    string Title,
    string Color,
    short Priority,
    TagGroupTypes TagGroupType
) : IRequest<Result>;
