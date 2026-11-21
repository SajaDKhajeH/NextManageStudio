namespace Studio.Application.Features.Reports.Queries.GetInvoicesReport;

/// <summary>
/// «گزارش فاکتورها». Period = invoice date. <see cref="PaymentStatus"/> is the customer's CURRENT account state, the same
/// rule the invoice list uses (sum of the family's debit − credit ledger): «بدهکار» when positive, otherwise «تسویه».
/// </summary>
public sealed class GetInvoicesReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    public long? ProjectTypeId { get; set; }
    /// <summary>«تسویه» | «بدهکار»; empty = all.</summary>
    public string PaymentStatus { get; set; }
}

public sealed class InvoiceReportRowDto
{
    public string Code { get; set; }
    public string Customer { get; set; }
    public string Date { get; set; }
    /// <summary>Items + tax.</summary>
    public decimal Amount { get; set; }
    public decimal Discount { get; set; }
    /// <summary>Amount − discount.</summary>
    public decimal InvoiceValue { get; set; }
    /// <summary>The customer's current debt (0 when settled or in credit).</summary>
    public decimal Balance { get; set; }
}
