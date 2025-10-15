using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Invoices.Commands.CreateInvoice;

public class CreateInvoiceCommandValidator : AbstractValidator<CreateInvoiceCommand>
{
    public CreateInvoiceCommandValidator(IStringLocalizer<SharedResource> localizer)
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

public class InvoiceDetailValidator : AbstractValidator<CreateInvoiceDetailRequest>
{
    public InvoiceDetailValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(d => d.ProductId).NotEmpty().WithMessage(localizer["ProductIdRequired"]);
        RuleFor(d => d.Price).GreaterThanOrEqualTo(0).WithMessage(localizer["PricePositive"]);
        RuleFor(d => d.Count).GreaterThan(0).WithMessage(localizer["CountPositive"]);
    }
}