namespace Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;

public class GetAllInvoicesOfProjectQuery : IRequest<List<InvoicesOfProjectDto>>
{
    public Guid ProjectId { get; set; }
}
