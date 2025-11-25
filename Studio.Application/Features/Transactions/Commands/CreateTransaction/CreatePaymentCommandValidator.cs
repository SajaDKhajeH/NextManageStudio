using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Transactions.Commands.CreatePayment;

public class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(p => p.Price).GreaterThan(0).WithMessage("مبلغ نمیتونه صفر باشه");
        RuleFor(p => p.TrackingCode).MaximumLength(59);
        RuleFor(p => p.Desc).MaximumLength(4000);
        RuleFor(p => p.Date)
            .NotEmpty()
            .WithMessage("لطفاً تاریخ را وارد کنید");

        RuleFor(p => p.Time)
            .NotEmpty()
            .WithMessage("لطفاً ساعت را وارد کنید");
    }
}
