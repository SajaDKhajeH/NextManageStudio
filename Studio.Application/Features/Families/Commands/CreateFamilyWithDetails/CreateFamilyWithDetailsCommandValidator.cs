using Microsoft.Extensions.Localization;
using Studio.Application.Features.Families.Commands.Shared;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommandValidator : FamilyUpsertValidator<CreateFamilyWithDetailsCommand>
{
    public CreateFamilyWithDetailsCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}