using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Families.Commands.Shared;

public class FamilyUpsertValidator<T> : BaseAbstractValidator<T> where T : IFamilyUpsert
{
    public FamilyUpsertValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(f => f.Title)
     .Must(CheckTitleEmpty)
     .WithMessage(localizer["Title is required."]);

        // APP-206: parents are optional — every parent rule runs only when the parent is sent (was a
        // NullReferenceException), and the always-true name rule is gone.
        When(x => x.Father != null, () =>
        {
            RuleFor(x => x.Father)
                .Must(CheckDate)
                .WithMessage("لطفاً تاریخ تولد پدر را بدرستی وارد نمایید");
            RuleFor(x => x.Father.Mobile).Must(CheckMobile)
                .WithMessage("لطفا شماره همراه پدر را بدرستی وارد کنید");
            RuleFor(x => x.Father.Id).GreaterThan(0).When(x => x.Father.Id.HasValue);
        });

        When(x => x.Mother != null, () =>
        {
            RuleFor(x => x.Mother)
                .Must(CheckDate)
                .WithMessage("لطفاً تاریخ تولد مادر را بدرستی وارد نمایید");
            RuleFor(x => x.Mother.Mobile).Must(CheckMobile)
                .WithMessage("لطفا شماره همراه مادر را بدرستی وارد کنید");
            RuleFor(x => x.Mother.Id).GreaterThan(0).When(x => x.Mother.Id.HasValue);
        });

        RuleForEach(f => f.Children).ChildRules(child =>
        {
            child.RuleFor(c => c.FirstName)
            .NotEmpty()
            .WithMessage(localizer["Child's first name is required."]);

            child.RuleFor(c => c.BirthDate)
            .NotEmpty()
            .WithMessage(localizer["Child's birth date is required."])
            .Must(CheckNullableDate)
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
}
