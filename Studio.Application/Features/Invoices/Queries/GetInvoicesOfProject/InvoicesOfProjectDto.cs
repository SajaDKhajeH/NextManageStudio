namespace Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;

public class InvoicesOfProjectDto
{
    public Guid Id { get; set; }
    public string Date { get; set; }
    public string Code { get; set; }
    public string Creator { get; set; }
    public string CreationDateTime { get; set; }
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal Discount { get; set; }
}
