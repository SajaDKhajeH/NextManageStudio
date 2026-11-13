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

        // APP-203: public endpoint — no past dates, and a timed booking needs a positive duration within the day.
        RuleFor(x => x.Date)
            .Must(x => new PersianDate(x).MiladiDate.Value.Date >= DateTime.Now.Date)
            .When(x => !string.IsNullOrEmpty(x.Date) && new PersianDate(x.Date).IsValidDate)
            .WithMessage("date must not be in the past!");

        RuleFor(x => x.Duration)
            .InclusiveBetween(0, ScheduleTimeRules.MaxDurationMinutes)
            .WithMessage("invalid duration!");

        RuleFor(x => x.Time)
            .Must(t => ScheduleTimeRules.IsTimeOfDay(t.Value))
            .When(x => x.Time.HasValue)
            .WithMessage("invalid time!");

        RuleFor(x => x.Duration)
            .Must((cmd, duration) => ScheduleTimeRules.FitsInDay(cmd.Time.Value, duration))
            .When(x => x.Time.HasValue && ScheduleTimeRules.IsTimeOfDay(x.Time.Value))
            .WithMessage("duration must be positive and the booking must end by midnight!");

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
