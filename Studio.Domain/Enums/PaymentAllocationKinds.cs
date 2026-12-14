namespace Studio.Domain.Enums;

/// <summary>How a <see cref="Entities.PaymentAllocation"/> came to exist (audit only; balances ignore it).</summary>
public enum PaymentAllocationKinds : byte
{
    /// <summary>Split of the payment when it was received (Pay/Create, cheque, online gateway).</summary>
    Receipt = 0,
    /// <summary>Free credit / prepayment used later (Finance/ApplyCredit, invoice «اعتبار قابل استفاده»).</summary>
    CreditApplied = 1,
    /// <summary>Moved from a reduced or deleted invoice to the project's oldest unpaid invoice.</summary>
    Released = 2,
    /// <summary>Written by the Finance V3 migration for payments recorded before allocations existed.</summary>
    Backfill = 3,
    /// <summary>Part of the payment paid back to the customer (Finance/RefundCredit).</summary>
    Refund = 4
}
