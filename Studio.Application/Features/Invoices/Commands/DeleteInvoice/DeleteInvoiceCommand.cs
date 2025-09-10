namespace Studio.Application.Features.Invoices.Commands.DeleteInvoice;

public record DeleteInvoiceCommand(long Id) : IRequest<Result>;