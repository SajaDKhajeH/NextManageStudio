using Studio.Domain.Entities.Invoices;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Events;

namespace Studio.Domain.Entities;

public class Transaction : BaseEntity
{
    public long FamilyId { get; set; }
    public Family Family { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }
    public long? InvoiceId { get; set; }
    public Invoice Invoice { get; set; }
    public long? ProjectId { get; set; }
    public Project Project { get; set; }
    public decimal BedPrice { get; set; }
    public decimal BesPrice { get; set; }
    public string PriceUnit { get; set; }
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    /// <summary>
    /// نحوه پرداخت
    /// </summary>
    public long? PayTypeId { get; set; }
    /// <summary>
    /// نحوه پرداخت
    /// </summary>
    public Item PayType { get; set; }
    /// <summary>
    /// بابت
    /// </summary>
    public PayRegards PayRegard { get; set; }
    public long? CashBankId { get; set; }
    public Item CashBank { get; set; }
    public string TrackingCode { get; set; }
    public string Description { get; set; }
    public long? OnlinePaymentId { get; set; }

    // ── Finance V3 (per customer / project / invoice status) ───────────────────────────────────────────────────────

    /// <summary>
    /// What happens to the part of this payment that no invoice/refund uses (its remainder): <c>false</c> = it is a
    /// prepayment of <see cref="ProjectId"/> (when set), <c>true</c> = it is the customer's free credit even though the
    /// payment was made for a project (excess sent to credit, or released from a reduced/deleted invoice).
    /// Without <see cref="ProjectId"/> the remainder is always free credit.
    /// </summary>
    public bool RemainderToCredit { get; set; }

    /// <summary>
    /// Voided instead of deleted: the row stays as history and a counter-entry (<see cref="VoidOfTransactionId"/> on the
    /// counter-entry) cancels its effect, so every Σ(BedPrice − BesPrice) nets out. Both rows carry <c>IsVoided</c>.
    /// A bounced/returned cheque's payment and its reversal are marked the same way.
    /// </summary>
    public bool IsVoided { get; set; }
    public string VoidReason { get; set; }
    public long? VoidedById { get; set; }
    public DateTime? VoidedTime { get; set; }
    /// <summary>Set on a counter-entry: the row it cancels.</summary>
    public long? VoidOfTransactionId { get; set; }
    public Transaction VoidOf { get; set; }

    /// <summary>The invoices (or refunds) this payment pays for. Only payments (credits) have allocations.</summary>
    public virtual ICollection<PaymentAllocation> Allocations { get; set; }

    /// <summary>A customer receipt that can carry allocations: an active, positive payment row.</summary>
    public bool IsAllocatableReceipt =>
        !IsVoided && VoidOfTransactionId == null && BesPrice > 0
        && (PayRegard == PayRegards.CustomerPay || PayRegard == PayRegards.ScheduleDeposit);

    /// <summary>Marks this row voided and returns its counter-entry (not added to any context).</summary>
    public Transaction BuildVoid(string reason, long? voidedById, DateTime now, string shamsiToday, string description)
    {
        IsVoided = true;
        VoidReason = reason;
        VoidedById = voidedById;
        VoidedTime = now;
        return new Transaction
        {
            TenantId = TenantId,
            FamilyId = FamilyId,
            InvoiceId = InvoiceId,
            ProjectId = ProjectId,
            ScheduleId = ScheduleId,
            PayTypeId = PayTypeId,
            CashBankId = CashBankId,
            PayRegard = PayRegard,
            PriceUnit = PriceUnit,
            TrackingCode = TrackingCode,
            BedPrice = -BedPrice,
            BesPrice = -BesPrice,
            Date = shamsiToday,
            MiladiDate = now,
            Description = description,
            IsVoided = true,
            VoidReason = reason,
            VoidedById = voidedById,
            VoidedTime = now,
            VoidOf = this
        };
    }

    private readonly List<IDomainEvent> _domainEvents = new();
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    public void AddDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Add(domainEvent);
    }

    public void RemoveDomainEvent(IDomainEvent domainEvent)
    {
        _domainEvents.Remove(domainEvent);
    }

    public void ClearDomainEvents()
    {
        _domainEvents.Clear();
    }
}
