using Studio.Domain.Enums;

namespace Studio.Application.Features.Transactions.Commands.CreatePayment;

public class CreatePaymentCommand : IRequest<Result<long>>
{
    public long? ProjectId { get; set; }
    public long? InvoiceId { get; set; }
    public long? FamilyId { get; set; }
    public long? CashBankId { get; set; }
    public decimal Price { get; set; }
    public long PayTypeId { get; set; }
    public string TrackingCode { get; set; }
    public string Desc { get; set; }
    public bool? IsCustomerOnlinePayment { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public long? ScheduleId { get; set; }
    public ShortUrlPaymentTypes ShortUrlPaymentType { get; set; } = ShortUrlPaymentTypes.ProjectDebit;
    /// <summary>
    /// Finance V3 «بابت»: how the amount is split across invoices. <c>null</c> = callers that do not send it (server
    /// default: deposits stay deposits, other payments settle the customer's debts oldest first).
    /// </summary>
    public Studio.Application.Features.Finance.Ledger.PaymentAllocationRequest Allocation { get; set; }
}
