using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public class DeleteInvoiceCommandValidator : AbstractValidator<DeleteInvoiceCommand>
{
    public DeleteInvoiceCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.InvoiceId).NotEmpty().WithMessage(localizer["InvoiceIdRequired"]);
    }
}