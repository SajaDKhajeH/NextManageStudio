using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Invoices.Queries.GetInvoices;

public class GetInvoicesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<InvoiceDto>>
{
    public long? FamilyId { get; set; }
    public string FromDate { get; set; }
    public string ToDate { get; set; }
}