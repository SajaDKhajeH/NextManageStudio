namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public record DeleteFamilyCommand(long FamilyId) : IRequest<Result>;