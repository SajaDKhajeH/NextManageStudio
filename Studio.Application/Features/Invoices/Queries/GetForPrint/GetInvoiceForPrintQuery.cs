namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public record GetInvoiceForPrintQuery(Guid Guid) : IRequest<Result<GetInvoiceForPrintDto>>;
