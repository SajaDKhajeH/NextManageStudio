namespace Studio.Application.Features.Invoices.Queries.GetForPrint;

public record GetInvoiceForPrintQuery(long Id) : IRequest<Result<GetInvoiceForPrintDto>>;
