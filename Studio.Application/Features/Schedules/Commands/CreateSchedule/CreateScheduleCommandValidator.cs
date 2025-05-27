using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule
{
    public class CreateScheduleCommandValidator : AbstractValidator<CreateScheduleCommand>
    {
        public CreateScheduleCommandValidator(IStringLocalizer<SharedResource> localizer)
        {
            RuleFor(i => i.FamilyId)
                .NotEmpty()
                .WithMessage(localizer["FamilyIdRequired"]);

            RuleFor(i => i.Date)
                .NotEmpty()
                .WithMessage(localizer["DateRequired"]);

            RuleFor(i => i.PhotoTopicId)
                .NotNull()
                .WithMessage(localizer["SubjectRequired"])
                .NotEmpty()
                .WithMessage(localizer["SubjectRequired"]);
        }
    }
}
