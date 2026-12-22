namespace Studio.Domain.Enums;

public enum FinancialAuditActions : byte
{
    ApplyCredit = 1,
    RefundCredit = 2,
    VoidPayment = 3,
    /// <summary>Credits picked on a new invoice (<c>Invoice/Create applyCredits</c>).</summary>
    InvoiceCreditApplied = 4,
    /// <summary>An invoice became smaller than what was paid on it (or was deleted): the surplus moved on.</summary>
    InvoiceSurplusReleased = 5
}
