using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

/// <summary>Rules shared by staff booking and rescheduling (APP-203: date, time format, duration).</summary>
public abstract class ScheduleCommandValidator<T> : AbstractValidator<T> where T : CreateScheduleCommand
{
    protected ScheduleCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.FamilyId)
            .NotEmpty()
            .WithMessage(localizer["FamilyIdRequired"]);

        RuleFor(i => i.Date)
            .NotEmpty()
            .WithMessage(localizer["DateRequired"])
            .Must(x => new PersianDate(x).IsValidDate)
            .WithMessage("تاریخ معتبر نیست!");

        RuleFor(i => i.PhotoTopicId)
            .NotNull()
            .WithMessage(localizer["SubjectRequired"])
            .NotEmpty()
            .WithMessage(localizer["SubjectRequired"]);

        RuleFor(i => i.Duration)
            .InclusiveBetween(0, ScheduleTimeRules.MaxDurationMinutes)
            .WithMessage("مدت زمان نوبت معتبر نیست");

        RuleFor(i => i.MinimumPhotoCount)
            .InclusiveBetween(1, ScheduleTimeRules.MaxMinimumPhotoCount)
            .WithMessage("حداقل تعداد عکس باید بین ۱ تا ۵۰ باشد");

        When(i => !string.IsNullOrWhiteSpace(i.Time), () =>
        {
            RuleFor(i => i.Time)
                .Must(x => ScheduleTimeRules.TryParseTime(x, out _))
                .WithMessage("ساعت نوبت معتبر نیست (قالب HH:mm)");

            RuleFor(i => i.Duration)
                .Must((cmd, duration) => !ScheduleTimeRules.TryParseTime(cmd.Time, out var start)
                                         || ScheduleTimeRules.FitsInDay(start, duration))
                .WithMessage("مدت زمان نوبت باید بیشتر از صفر باشد و نوبت تا پایان همان روز تمام شود");
        });
    }
}

public class CreateScheduleCommandValidator(IStringLocalizer<SharedResource> localizer)
    : ScheduleCommandValidator<CreateScheduleCommand>(localizer);
