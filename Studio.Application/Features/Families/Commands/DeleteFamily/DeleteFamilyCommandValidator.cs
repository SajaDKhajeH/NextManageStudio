using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Families.Commands.DeleteFamily;

public class DeleteFamilyCommandValidator : AbstractValidator<DeleteFamilyCommand>
{
    public DeleteFamilyCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(f => f.FamilyId)
        .NotEmpty()
        .WithMessage(localizer["FamilyId is required."]);
    }
}