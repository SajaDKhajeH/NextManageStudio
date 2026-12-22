using Studio.Domain.Enums;

namespace Studio.Application.Dtos.ShortUrl;

public class ShortUrlPaymentInfo
{
    public long? ScheduleId { get; set; }
    public long? ProjectId { get; set; }
    public long? InvoiceId { get; set; }
    public long FamilyId { get; set; }
    public long PersonId { get; set; }
    public decimal Price { get; set; }
    public bool IsToman { get; set; }
    public ShortUrlPaymentTypes ShortUrlPaymentType { get; set; }
    public bool AcceptRulesBeforePay { get; set; }
    /// <summary>
    /// Finance V3 «بابت» chosen when the link was sent; applied when the gateway confirms (against the balances of that
    /// moment, never refused). Keep it the LAST property: <c>ProjectSpecifications</c> matches <c>"ProjectId":N,</c> in the JSON.
    /// </summary>
    public Studio.Application.Features.Finance.Ledger.PaymentAllocationRequest Allocation { get; set; }
}