namespace Studio.Application.Features.Tags.Tags.Commands.AssignTagToFamily;

public record AssignTagToFamilyCommand(
    long FamilyId,
    long TagId
) : IRequest<Result>;
