namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

public class PaymentsOfProjectDto
{
    public long Id { get; set; }
    public decimal Price { get; set; }
    public string Bank { get; set; }
    public string PayType { get; set; }
    public string TrackingCode { get; set; }
    public string DateTime { get; set; }
    public string Creator { get; set; }
    /// <summary>Finance V3: what the payment paid: <c>[{ invoiceCode, projectCode, amount }]</c>; empty = free credit.</summary>
    public List<PaymentAllocationDto> Allocations { get; set; } = new();
    /// <summary>Finance V3: when present the page shows «ابطال» (Pay/Void) instead of delete.</summary>
    public bool IsVoided { get; set; }
    public string VoidReason { get; set; }
}

public class PaymentAllocationDto
{
    public string InvoiceCode { get; set; }
    public string ProjectCode { get; set; }
    public decimal Amount { get; set; }
}
