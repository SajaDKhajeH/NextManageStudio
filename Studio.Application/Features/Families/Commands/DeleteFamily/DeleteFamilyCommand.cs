namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public record DeleteFamilyCommand(Guid FamilyId) : IRequest<Result>;