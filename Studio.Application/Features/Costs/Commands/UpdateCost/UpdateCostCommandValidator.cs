using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Costs.Commands.CreateCost;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Costs.Commands.UpdateCost;

public class UpdateCostCommandValidator : AbstractValidator<CreateCostCommand>
{
    public UpdateCostCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(p => p.Price).GreaterThan(0).WithMessage("مبلغ نمیتونه صفر باشه");

        RuleFor(x => x.PayTypeId).NotEmpty().WithMessage("طریقه پرداخت را مشخص کنید");

        RuleFor(x => x.ExpenseTypeId).NotEmpty().WithMessage("موضوع پرداخت را مشخص کنید");

        RuleFor(x => x.PayFromId).NotEmpty().WithMessage("شخص پرداخت کننده را مشخص کنید");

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
