using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommandValidator : AbstractValidator<CreateCostCommand>
{
    public CreateCostCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(p => p.Price).GreaterThan(0).WithMessage("مبلغ نمیتونه صفر باشه");
        RuleFor(p => p.Date)
            .NotEmpty()
            .Length(10)
            .WithMessage("لطفا تاریخ معتبر وارد کنید")
            .Must(x => new PersianDate(x).MiladiDate != null)
            .WithMessage("لطفا تاریخ معتبر وارد کنید");
        RuleFor(p => p.TrackingCode).MaximumLength(59);
        RuleFor(p => p.Desc).MaximumLength(4000);
    }
}