namespace Studio.Application.Features.Reports.Queries.GetExpensesReport;

/// <summary>«گزارش هزینه‌ها» (Admin only), by payment date.</summary>
public sealed class GetExpensesReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    /// <summary>Expense-type item id (Category ExpenseType).</summary>
    public long? ExpenseTypeId { get; set; }
    /// <summary>Person id of the paying user.</summary>
    public long? PayerId { get; set; }
}

public sealed class ExpenseReportRowDto
{
    public string Date { get; set; }
    public string ExpenseType { get; set; }
    public decimal Amount { get; set; }
    public string Payer { get; set; }
    public string Receiver { get; set; }
    public string Method { get; set; }
}
