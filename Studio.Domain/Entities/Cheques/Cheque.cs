using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Domain.Entities.Cheques;

/// <summary>
/// A cheque received from a customer (FE-HIGH-06). While <see cref="ChequeStatuses.Pending"/> it is <b>not</b> money
/// received: no <see cref="Transaction"/> exists until it is cleared, so debts and invoice balances are unaffected.
/// Clearing records exactly one payment (<see cref="ClearedTransactionId"/>) and is final.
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

    /// <summary>When / where it was received (payment modal), used for the payment when it clears.</summary>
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
    public long? ClearedTransactionId { get; private set; }
    public Transaction ClearedTransaction { get; private set; }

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

    /// <summary>A cleared cheque has a payment behind it; it is reversed through a normal entry, never deleted.</summary>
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

    /// <summary>Marks the cheque collected and links the payment recorded for it.</summary>
    public bool TryClear(string clearedDate, long cashBankId, Transaction payment)
    {
        if (!AllowedNext(Status).Contains(ChequeStatuses.Cleared))
            return false;
        Status = ChequeStatuses.Cleared;
        ClearedDate = clearedDate;
        CashBankId = cashBankId;
        ClearedTransaction = payment;
        Version++;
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
