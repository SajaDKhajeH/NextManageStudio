using Microsoft.Extensions.Localization;
using Studio.Application.Features.Families.Commands.Shared;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

public class UpdateFamilyWithDetailsCommandValidator : FamilyUpsertValidator<UpdateFamilyWithDetailsCommand>
{
    public UpdateFamilyWithDetailsCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}
