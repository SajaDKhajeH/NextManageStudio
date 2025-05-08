namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public record DeleteInvoiceCommand(Guid InvoiceId) : IRequest<Result>;