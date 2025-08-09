using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Families.Commands.CreateFamilyWithDetails;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Families.Commands.UpdateFamilyWithDetails;

public class UpdateFamilyWithDetailsCommandValidator : AbstractValidator<UpdateFamilyWithDetailsCommand>
{
    public UpdateFamilyWithDetailsCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(f => f.Title)
               .NotEmpty()
               .WithMessage(localizer["Title is required."]);

        RuleFor(x => x.Father)
            .Must(CheckPersonName)
            .WithMessage("لطفاً نام و نام خانوادگی پدر را بدرستی وارد نمایید")
            .Must(CheckDate)
            .WithMessage("لطفاً تاریخ تولد پدر را بدرستی وارد نمایید");

        RuleFor(x => x.Mother).Must(CheckPersonName)
            .WithMessage("لطفاً نام و نام خانوادگی مادر را بدرستی وارد نمایید")
            .Must(CheckDate)
            .WithMessage("لطفاً تاریخ تولد مادر را بدرستی وارد نمایید");

        RuleFor(x => x.Father.Mobile).Must(CheckMobile)
            .WithMessage("لطفا شماره همراه پدر را بدرستی وارد کنید");

        RuleFor(x => x.Mother.Mobile).Must(CheckMobile)
            .WithMessage("لطفا شماره همراه مادر را بدرستی وارد کنید");

        RuleForEach(f => f.Children).ChildRules(child =>
        {
            child.RuleFor(c => c.FirstName)
            .NotEmpty()
            .WithMessage(localizer["Child's first name is required."]);

            child.RuleFor(c => c.BirthDate)
            .NotEmpty()
            .WithMessage(localizer["Child's birth date is required."])
            .Must(CheckDate)
            .WithMessage("لطفاً تاریخ تولد فرزند را بدرستی وارد نمایید");
        });
    }
    private bool CheckDate(PersonDto person)
    {
        if (person.HasData())
        {
            var birthDate = new PersianDate(person.BirthDate);
            if (birthDate.HasDate && !birthDate.IsValidDate)
            {
                return false;
            }
        }
        return true;
    }
    private bool CheckDate(string birthDate)
    {
        if (!string.IsNullOrEmpty(birthDate))
        {
            var BirthDate = new PersianDate(birthDate);
            if (BirthDate.HasDate && !BirthDate.IsValidDate)
            {
                return false;
            }
        }
        return true;
    }
    private bool CheckMobile(string mobile)
    {
        if (string.IsNullOrEmpty(mobile))
            return true;
        return mobile.IsValidMobile();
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
