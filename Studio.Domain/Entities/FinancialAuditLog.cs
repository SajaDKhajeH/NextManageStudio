namespace Studio.Domain.Entities;

/// <summary>
/// Finance V3: append-only log of financial corrections (credit used, credit refunded, payment voided, invoice surplus
/// released). Written in the same transaction as the change. Who and when come from the creation info.
/// </summary>
public class FinancialAuditLog : BaseTenantEntity
{
    public FinancialAuditActions Action { get; set; }
    public long FamilyId { get; set; }
    public long? ProjectId { get; set; }
    public long? InvoiceId { get; set; }
    /// <summary>The payment / refund / voided row the action is about, when there is one.</summary>
    public long? TransactionId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; }
    /// <summary>JSON: the allocations written or released (<c>[{ paymentId, invoiceId, amount }]</c>).</summary>
    public string DetailsJson { get; set; }
}
