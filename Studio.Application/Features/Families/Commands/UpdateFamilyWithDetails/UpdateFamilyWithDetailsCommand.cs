using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

public class UpdateFamilyWithDetailsCommand : CreateFamilyWithDetailsCommand
{
    public long Id { get; set; }
}
