using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Invoices.Commands.UpdateDeliveredStatus;

public class UpdateInvoiceDeliveredStatusCommandValidator : AbstractValidator<UpdateInvoiceDeliveredStatusCommand>
{
    public UpdateInvoiceDeliveredStatusCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.InvoiceId).NotEmpty().WithMessage(localizer["InvoiceIdRequired"]);
    }
}