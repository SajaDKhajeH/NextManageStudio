namespace Studio.Application.Features.Invoices.Queries.GetInvoice;

public record GetInvoiceQuery(long Id) : IRequest<Result<GetInvoiceDto>>;