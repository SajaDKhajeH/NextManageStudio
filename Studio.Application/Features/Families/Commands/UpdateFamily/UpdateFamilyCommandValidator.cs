using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Families.Commands.UpdateFamily;

public class UpdateFamilyCommandValidator : AbstractValidator<UpdateFamilyCommand>
{
    public UpdateFamilyCommandValidator(IStringLocalizer<SharedResource> localizer)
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

        RuleForEach(f => f.Children).ChildRules(c =>
        {
            c.RuleFor(child => child.FirstName)
            .NotEmpty()
            .WithMessage(localizer["Child's First Name is required."]);

            c.RuleFor(child => child.BirthDate)
            .NotEmpty()
            .WithMessage(localizer["Child's Birth Date is required."]);
        });
    }
}