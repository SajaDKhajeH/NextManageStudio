using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Notification.Commands.CreateNotification;

public class CreateNotificationCommandValidator :
    AbstractValidator<CreateNotificationCommand>
{
    public CreateNotificationCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Text)
            .NotEmpty()
            .WithMessage("لطفا متن پیام را وارد کنید");

        RuleFor(x => x)
            .Must(x => x.SendToFather || x.SendToMother)
            .WithMessage("شخصی برای ارسال پیام انتخاب نشده، لطفاً خانم یا آقا را انتخاب کنید");


        RuleFor(x => x)
            .Must(x => x.FamilyIds?.Any() ?? false)
            .WithMessage("خانواده ای برای ارسال پیام انتخاب نشده،لطفاً خانواده(های) مورد نظر را انتخاب کنید");
    }
}