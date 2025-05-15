namespace Studio.Application.Features.Invoices.Queries.GetInvoice;
public record GetInvoiceQuery(Guid Id) : IRequest<Result<GetInvoiceDto>>;
