using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Queries.GetAppointments;

public class GetAppointmentsValidator : AbstractValidator<GetAppointmentsQuery>
{
    public GetAppointmentsValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Date)
            .NotEmpty()
            .WithMessage("date is required!")
            .Must(x => new PersianDate(x).IsValidDate)
            .WithMessage("invalid date!");
    }
}