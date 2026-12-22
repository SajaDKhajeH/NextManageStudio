using Studio.Domain.Entities.Invoices;

namespace Studio.Domain.Entities;

/// <summary>
/// Finance V3: which part of a customer payment (<see cref="Payment"/>, a credit <see cref="Transaction"/>) pays which
/// invoice — or, for a refund, which part of the payment was given back (<see cref="RefundTransaction"/>). Exactly one of
/// <see cref="InvoiceId"/> / <see cref="RefundTransactionId"/> is set (database check).
/// <para>
/// Invoice balance = its ledger rows (price − discount) − Σ its active allocations. The part of a payment no allocation
/// uses is a project prepayment or the customer's free credit (see <see cref="Transaction.RemainderToCredit"/>).
/// Allocations only redistribute money already in the ledger: they never change Σ(BedPrice − BesPrice).
/// Soft-deleted when released (payment voided, cheque bounced, invoice reduced/deleted) so the history stays.
/// </para>
/// </summary>
public class PaymentAllocation : BaseEntity
{
    public long PaymentId { get; set; }
    public Transaction Payment { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? RefundTransactionId { get; set; }
    public Transaction RefundTransaction { get; set; }
    public decimal Amount { get; set; }
    public PaymentAllocationKinds Kind { get; set; }
}
