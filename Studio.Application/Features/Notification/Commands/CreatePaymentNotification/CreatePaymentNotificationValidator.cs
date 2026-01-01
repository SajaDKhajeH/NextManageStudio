using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Notification.Commands.CreatePaymentNotification;

public class CreatePaymentNotificationValidator : AbstractValidator<CreatePaymentNotificationCommand>
{
    public CreatePaymentNotificationValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.Text)
            .NotEmpty()
            .WithMessage("لطفا متن پیام را وارد کنید");

        RuleFor(x => x.Price)
            .GreaterThan(0)
            .WithMessage("لطفا مبلغ معتبر وارد کنید");

        RuleFor(x => x)
            .Must(x => x.SendToFather || x.SendToMother)
            .WithMessage("شخصی برای ارسال پیام انتخاب نشده، لطفاً خانم یا آقا را انتخاب کنید");
    }
}