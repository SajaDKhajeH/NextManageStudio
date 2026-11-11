using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.CreateApointment;

public class CreateApointmentValidator : BaseAbstractValidator<CreateApointmentCommand>
{
    public CreateApointmentValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Mobile).Must(CheckMobile)
            .WithMessage("لطفا شماره همراه را بدرستی وارد کنید");

        RuleFor(x => x.Date)
            .NotEmpty()
            .WithMessage("date is required!")
            .Must(x => new PersianDate(x).IsValidDate)
            .WithMessage("invalid date!");

        RuleFor(x => x.Title)
         .NotEmpty()
         .WithMessage("title is required!");

        RuleFor(x => x.DepositPrice)
            .GreaterThanOrEqualTo(0)
            .WithMessage("depositPrice must not be negative!");

        RuleFor(x => x.Desc)
            .MaximumLength(OnlineBookingNote.MaxCallerDescriptionLength)
            .WithMessage($"desc must be at most {OnlineBookingNote.MaxCallerDescriptionLength} characters!");
    }
}
