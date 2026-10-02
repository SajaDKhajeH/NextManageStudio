namespace Studio.Application.Features.Tags.Tags.Commands.UnassignTagFromFamily;

public record UnassignTagFromFamilyCommand(
    long FamilyId,
    long TagId
) : IRequest<Result>;
