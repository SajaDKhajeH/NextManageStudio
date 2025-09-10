using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Projects.Commands.SendMessage;

public class ProjectSendMessageCommandValidator : AbstractValidator<ProjectSendMessageCommand>
{
    public ProjectSendMessageCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x)
            .Must(x => x.SendToMother || x.SendToFather)
            .WithMessage("شخصی برای ارسال پیام انتخاب نشده!");

    }
}