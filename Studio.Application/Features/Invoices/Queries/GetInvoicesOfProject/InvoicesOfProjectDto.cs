namespace Studio.Application.Features.Invoices.Queries.GetInvoicesOfProject;

public class InvoicesOfProjectDto
{
    public long Id { get; set; }
    /// <summary>Access key of the printable invoice (same as <c>InvoiceDto.Guid</c>).</summary>
    public Guid Guid { get; set; }
    public string Date { get; set; }
    public string Code { get; set; }
    public string Creator { get; set; }
    public string CreationDateTime { get; set; }
    public decimal Price { get; set; }
    public decimal Tax { get; set; }
    public decimal FinalPrice { get; set; }
    public decimal Discount { get; set; }
    /// <summary>Finance V3: paid on this invoice (allocations).</summary>
    public decimal PaidAmount { get; set; }
    /// <summary>Finance V3: remaining of this invoice.</summary>
    public decimal Balance { get; set; }
}
