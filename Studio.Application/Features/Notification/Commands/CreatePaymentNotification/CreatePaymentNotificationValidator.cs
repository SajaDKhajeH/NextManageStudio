using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public class CreatePaymentNotificationValidator : AbstractValidator<CreatePaymentNotificationCommand>
{
    public CreatePaymentNotificationValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Text)
            .NotEmpty()
            .WithMessage("لطفا متن پیام را وارد کنید");
    }
}