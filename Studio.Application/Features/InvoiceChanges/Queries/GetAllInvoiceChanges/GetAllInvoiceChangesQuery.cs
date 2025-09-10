using Studio.Application.Dtos;

namespace Studio.Application.Features.InvoiceChanges.Queries.GetAllInvoiceChanges;

public record GetAllInvoiceChangesQuery : IRequest<List<ItemComboBoxDto>>
{
    public long InvoiceId { get; set; }
}
