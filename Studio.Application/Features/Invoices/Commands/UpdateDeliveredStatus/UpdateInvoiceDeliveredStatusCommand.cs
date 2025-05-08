namespace Studio.Application.Features.Invoices.Commands.UpdateDeliveredStatus;

public record UpdateInvoiceDeliveredStatusCommand(
 Guid InvoiceId,
 bool Delivered
) : IRequest<Result>;