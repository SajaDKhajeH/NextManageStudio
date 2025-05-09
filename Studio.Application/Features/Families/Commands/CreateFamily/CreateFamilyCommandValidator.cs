using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Families.Commands.CreateFamily;

public class CreateFamilyCommandValidator : AbstractValidator<CreateFamilyCommand>
{
    public CreateFamilyCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(f => f.Title)
        .NotEmpty()
        .WithMessage(localizer["Title is required."]);

        RuleFor(f => f.MarriageDate)
        .NotEmpty()
        .WithMessage(localizer["Marriage date is required."]);

        RuleFor(f => f.FatherMobile)
        .MaximumLength(14)
        .Matches(@"^\d+$")
        .WithMessage(localizer["Mobile number must be numeric."]);

        RuleFor(f => f.MotherMobile)
        .MaximumLength(14)
        .Matches(@"^\d+$")
        .WithMessage(localizer["Mobile number must be numeric."]);
    }
}