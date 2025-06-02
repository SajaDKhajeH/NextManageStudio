using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

public class UpdateFamilyWithDetailsCommandValidator : AbstractValidator<UpdateFamilyWithDetailsCommand>
{
    public UpdateFamilyWithDetailsCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(f => f.Title)
        .NotEmpty()
        .WithMessage(localizer["Title is required."]);

        RuleFor(x => x.Father).Must(CheckPersonName)
            .WithMessage("لطفاً نام و نام خانوادگی پدر را بدرستی وارد نمایید");

        RuleFor(x => x.Mother).Must(CheckPersonName)
            .WithMessage("لطفاً نام و نام خانوادگی مادر را بدرستی وارد نمایید");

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

    private bool CheckPersonName(PersonDto person)
    {
        if (!person.HasData())
            return true;

        if (string.IsNullOrEmpty(person.FirstName) || string.IsNullOrEmpty(person.LastName))
            return false;

        return true;
    }
}
