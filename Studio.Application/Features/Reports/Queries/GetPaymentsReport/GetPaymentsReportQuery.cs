namespace Studio.Application.Features.Reports.Queries.GetPaymentsReport;

/// <summary>
/// «گزارش پرداختی‌ها»: money RECEIVED from customers (customer payments and schedule deposits with a credit amount),
/// by payment date. Online payments are the ones linked to an online-gateway record.
/// </summary>
public sealed class GetPaymentsReportQuery : ReportQueryBase, IRequest<Result<ReportPayloadDto>>
{
    /// <summary>Payment-method item id (Category PayType).</summary>
    public long? PayTypeId { get; set; }
    /// <summary>Person id of whoever registered the payment.</summary>
    public long? RegistrarId { get; set; }
}

public sealed class PaymentReportRowDto
{
    public string Customer { get; set; }
    public string Date { get; set; }
    public decimal Amount { get; set; }
    public string Method { get; set; }
    public string Registrar { get; set; }
    public string ProjectCode { get; set; }
}
