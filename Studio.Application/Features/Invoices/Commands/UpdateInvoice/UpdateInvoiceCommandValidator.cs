using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Features.Invoices.Commands.CreateInvoice;

namespace Studio.Application.Features.Invoices.Commands.UpdateInvoice;

/// <summary>
/// APP-303: targets <see cref="UpdateInvoiceCommand"/> (was AbstractValidator&lt;CreateInvoiceCommand&gt;, so DI never ran
/// it for updates and ran it twice for creates). Same rules as create, plus the id.
/// </summary>
public class UpdateInvoiceCommandValidator : AbstractValidator<UpdateInvoiceCommand>
{
    public UpdateInvoiceCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        Include(new CreateInvoiceCommandValidator(localizer));
        RuleFor(i => i.Id).GreaterThan(0);
    }
}
