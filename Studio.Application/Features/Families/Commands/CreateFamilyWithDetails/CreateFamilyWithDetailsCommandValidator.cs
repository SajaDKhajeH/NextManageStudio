using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

public class CreateFamilyWithDetailsCommandValidator : AbstractValidator<CreateFamilyWithDetailsCommand>
{
    public CreateFamilyWithDetailsCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(f => f.Title)
        .NotEmpty()
        .WithMessage(localizer["Title is required."]);

        RuleFor(f => f.Father.FirstName)
        .NotEmpty()
        .WithMessage(localizer["Father's first name is required."]);

        RuleFor(f => f.Father.LastName)
        .NotEmpty()
        .WithMessage(localizer["Father's last name is required."]);

        RuleFor(f => f.Father.Mobile)
        .NotEmpty()
        .Matches(@"^\d{10,14}$")
        .WithMessage(localizer["Father's mobile number should be valid."]);

        RuleFor(f => f.Mother.FirstName)
        .NotEmpty()
        .WithMessage(localizer["Mother's first name is required."]);

        RuleFor(f => f.Mother.LastName)
        .NotEmpty()
        .WithMessage(localizer["Mother's last name is required."]);

        RuleFor(f => f.Mother.Mobile)
        .NotEmpty()
        .Matches(@"^\d{10,14}$")
        .WithMessage(localizer["Mother's mobile number should be valid."]);

        RuleForEach(f => f.Children).ChildRules(child =>
        {
            child.RuleFor(c => c.FirstName)
            .NotEmpty()
            .WithMessage(localizer["Child's first name is required."]);

            child.RuleFor(c => c.BirthDate)
            .NotEmpty()
            .WithMessage(localizer["Child's birth date is required."]);
        });
    }
}