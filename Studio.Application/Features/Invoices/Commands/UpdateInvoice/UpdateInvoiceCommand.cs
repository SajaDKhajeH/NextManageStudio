using Studio.Application.Features.Invoices.Commands.CreateInvoice;

namespace Studio.Application.Features.Invoices.Commands.UpdateInvoice;

public class UpdateInvoiceCommand : CreateInvoiceCommand
{
    public long Id { get; set; }
}
