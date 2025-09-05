namespace Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;

public class GetAllInvoicesOfProjectQuery : IRequest<List<InvoicesOfProjectDto>>
{
    public long ProjectId { get; set; }
}
