namespace Studio.Application.Features.InvoiceStatuses.Commands.DeleteInvoiceStatus;

public record DeleteInvoiceStatusCommand(int Id) : IRequest<Result>;
