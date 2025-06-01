using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Payments.Commands.CreatePayment;

public class CreatePaymentCommandValidator : AbstractValidator<CreatePaymentCommand>
{
    public CreatePaymentCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(p => p.Price).GreaterThan(0).WithMessage("مبلغ نمیتونه صفر باشه");
        RuleFor(p => p.TrackingCode).MaximumLength(59);
        RuleFor(p => p.Desc).MaximumLength(4000);
    }
}
