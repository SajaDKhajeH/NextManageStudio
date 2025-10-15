using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Invoices.Commands.CreateInvoice;

namespace Studio.Application.Features.Invoices.Commands.UpdateInvoice;

public class UpdateInvoiceCommandValidator : AbstractValidator<CreateInvoiceCommand>
{
    public UpdateInvoiceCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.FamilyId).NotEmpty().WithMessage(localizer["FamilyIdRequired"]);
        RuleFor(i => i.Date).NotEmpty().WithMessage(localizer["DateRequired"]);
        RuleFor(i => i.SumPrice).GreaterThanOrEqualTo(0).WithMessage(localizer["SumPricePositive"]);
        RuleFor(i => i.DiscountPrice).GreaterThanOrEqualTo(0).WithMessage("مبلغ تخفیف نمی تواند کمتر از صفر باشد");
        RuleFor(i => i.DiscountPercent).GreaterThanOrEqualTo(0).WithMessage("درصد تخفیف نمی تواند کمتر از صفر باشد");
        RuleFor(i => i.InvoiceDetails).NotEmpty().WithMessage(localizer["InvoiceDetailsRequired"]);
        RuleForEach(i => i.InvoiceDetails).SetValidator(new InvoiceDetailValidator(localizer));
    }
}
