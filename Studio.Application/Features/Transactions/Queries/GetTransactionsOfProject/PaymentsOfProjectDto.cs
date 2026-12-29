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
    /// <summary>A bounced / returned cheque, or a payment voided by hand before that action was removed (2026-12-29).</summary>
    public bool IsVoided { get; set; }
    public string VoidReason { get; set; }
    /// <summary>The part of <see cref="Price"/> that belongs to the listed project; this, not <see cref="Price"/>, goes into its totals.</summary>
    public decimal ThisProjectAmount { get; set; }
    /// <summary>True when the payment also paid other projects or free credit (shown differently by the page).</summary>
    public bool IsSplit { get; set; }
    /// <summary>Who the payment was spent on: this project, other projects, free credit.</summary>
    public List<PaymentPartDto> Parts { get; set; } = new();
}

public class PaymentPartDto
{
    public string ProjectCode { get; set; }
    public decimal Amount { get; set; }
    public bool IsCurrentProject { get; set; }
    public bool IsFreeCredit { get; set; }
}

public class PaymentAllocationDto
{
    public string InvoiceCode { get; set; }
    public string ProjectCode { get; set; }
    public decimal Amount { get; set; }
}
