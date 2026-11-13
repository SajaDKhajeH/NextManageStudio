using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Schedules.Commands.CreateSchedule;

namespace Studio.Application.Features.Schedules.Commands.UpdateSchedule;

/// <summary>APP-203: rescheduling had no validator at all.</summary>
public class UpdateScheduleCommandValidator : ScheduleCommandValidator<UpdateScheduleCommand>
{
    public UpdateScheduleCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
        RuleFor(i => i.Id).GreaterThan(0);
    }
}
