using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;


public class UpdateFamilyWithDetailsCommand : CreateFamilyWithDetailsCommand
{
    public Guid Id { get; set; }
}
