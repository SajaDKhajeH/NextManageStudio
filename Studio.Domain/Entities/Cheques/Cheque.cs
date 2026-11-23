using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;

namespace Studio.Domain.Entities.Cheques;

/// <summary>
/// A cheque received from a customer (FE-HIGH-06). The customer's payment (<see cref="PaymentTransaction"/>) is recorded
/// <b>when the cheque is received</b>, so the debt drops immediately. Clearing only changes the status. A bounced or
/// returned cheque has that payment reversed exactly once by a counter-entry (<see cref="ReversalTransaction"/>);
/// re-presenting a bounced cheque records a fresh payment. Invariant: a payment is active iff the status is Pending or Cleared.
/// </summary>
public class Cheque : BaseEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }

    public decimal Amount { get; set; }
    public string CheckNumber { get; set; }
    public string BankName { get; set; }
    public string BranchName { get; set; }
    public string OwnerName { get; set; }
    /// <summary>Shamsi due date <c>yyyy/MM/dd</c> (sortable as text).</summary>
    public string DueDate { get; set; }
    public string Description { get; set; }

    /// <summary>When / where it was received (payment modal); the date and account of its payment.</summary>
    public string ReceivedDate { get; set; }
    public string ReceivedTime { get; set; }
    public long? PayTypeId { get; set; }
    public Item PayType { get; set; }
    public long? CashBankId { get; set; }
    public Item CashBank { get; set; }
    public string TrackingCode { get; set; }
    /// <summary>Schedule deposit or project/invoice debt — decides the payment's <see cref="PayRegards"/>.</summary>
    public ShortUrlPaymentTypes PaymentPurpose { get; set; } = ShortUrlPaymentTypes.ProjectDebit;

    public ChequeStatuses Status { get; private set; } = ChequeStatuses.Pending;
    /// <summary>Optimistic concurrency: incremented on every change; writes must send the version they read.</summary>
    public int Version { get; private set; } = 1;

    /// <summary>Groups the cheques of one payment-modal submit; with the key it makes a resubmit idempotent.</summary>
    public Guid BatchId { get; set; }
    public string IdempotencyKey { get; set; }

    public string ClearedDate { get; private set; }
    /// <summary>The customer payment recorded at receipt (credit). Kept after a reversal as the audit link.</summary>
    public long? PaymentTransactionId { get; private set; }
    public Transaction PaymentTransaction { get; private set; }
    /// <summary>The counter-entry that cancelled <see cref="PaymentTransaction"/> (bounced / returned). Set at most once per payment.</summary>
    public long? ReversalTransactionId { get; private set; }
    public Transaction ReversalTransaction { get; private set; }

    public bool HasPayment => PaymentTransaction != null || PaymentTransactionId.HasValue;
    public bool IsPaymentReversed => ReversalTransaction != null || ReversalTransactionId.HasValue;
    /// <summary>A payment exists and has not been reversed — the cheque currently counts as money received.</summary>
    public bool HasActivePayment => HasPayment && !IsPaymentReversed;

    public ICollection<ChequeHistory> History { get; set; } = new List<ChequeHistory>();

    /// <summary>Statuses reachable from <paramref name="from"/>. Cleared and Returned are terminal.</summary>
    public static IReadOnlyList<ChequeStatuses> AllowedNext(ChequeStatuses from) => from switch
    {
        ChequeStatuses.Pending => [ChequeStatuses.Cleared, ChequeStatuses.Bounced, ChequeStatuses.Returned],
        ChequeStatuses.Bounced => [ChequeStatuses.Pending, ChequeStatuses.Returned],
        _ => []
    };

    /// <summary>Details can be corrected until the money is collected or the cheque handed back.</summary>
    public bool IsEditable => Status is ChequeStatuses.Pending or ChequeStatuses.Bounced;

    /// <summary>A cleared cheque has been collected; it is never deleted. A pending one is deleted together with a reversal of its payment.</summary>
    public bool IsDeletable => Status != ChequeStatuses.Cleared;

    public void Touch() => Version++;

    /// <summary>Moves to <paramref name="next"/> (non-clearing transitions). Returns false when not allowed.</summary>
    public bool TryChangeStatus(ChequeStatuses next)
    {
        if (next == ChequeStatuses.Cleared || !AllowedNext(Status).Contains(next))
            return false;
        Status = next;
        Version++;
        return true;
    }

    /// <summary>
    /// Links the payment recorded for this cheque (at receipt, or when a bounced cheque is re-presented). Refused while
    /// an unreversed payment already exists, so a retry can never record the money twice.
    /// </summary>
    public bool TryRecordPayment(Transaction payment)
    {
        if (payment == null || HasActivePayment)
            return false;
        PaymentTransaction = payment;
        ReversalTransaction = null;
        return true;
    }

    /// <summary>Marks the cheque collected. Status only — the payment already exists, so no money moves.</summary>
    public bool TryClear(string clearedDate)
    {
        if (!HasActivePayment || !AllowedNext(Status).Contains(ChequeStatuses.Cleared))
            return false;
        Status = ChequeStatuses.Cleared;
        ClearedDate = clearedDate;
        Version++;
        return true;
    }

    /// <summary>Links the counter-entry that cancels the payment. Refused when there is no payment or it was already reversed.</summary>
    public bool TryReversePayment(Transaction reversal)
    {
        if (reversal == null || !HasActivePayment)
            return false;
        ReversalTransaction = reversal;
        return true;
    }
}

/// <summary>Audit entry of a cheque: who did what, why, and which fields changed (old → new).</summary>
public class ChequeHistory : BaseTenantEntity
{
    public long ChequeId { get; set; }
    public Cheque Cheque { get; set; }
    public ChequeHistoryActions Action { get; set; }
    public string Note { get; set; }
    /// <summary>JSON array of <c>{ field, oldValue, newValue }</c>.</summary>
    public string ChangesJson { get; set; }
}
