namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public record GetInvoiceForPrintQuery(Guid Id) : IRequest<Result<GetInvoiceForPrintDto>>;
