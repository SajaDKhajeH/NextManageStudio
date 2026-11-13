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

        // APP-401: the send runs inside the request — bound it until the outbox (MAJ-02) takes over.
        RuleFor(x => x.FamilyIds)
            .Must(ids => ids == null || ids.Distinct().Count() <= CreateNotificationCommandHandler.MaxFamilies)
            .WithMessage($"حداکثر {CreateNotificationCommandHandler.MaxFamilies} خانواده در هر ارسال قابل انتخاب است");

        RuleFor(x => x.Text)
            .MaximumLength(CreateNotificationCommandHandler.MaxTextLength)
            .WithMessage($"متن پیام حداکثر {CreateNotificationCommandHandler.MaxTextLength} کاراکتر است");
    }
}