namespace Studio.Domain.Entities;

public enum CustomerBalanceOperationKinds : byte
{
    /// <summary>A customer refund (idempotency record of <c>POST /CustomerBalance/Refund</c>).</summary>
    Refund = 1,
    /// <summary>A debt-SMS preview: the immutable snapshot a later send is bound to.</summary>
    DebtSmsPreview = 2,
    /// <summary>A committed debt-SMS send (idempotency record of <c>POST /CustomerBalance/SendDebtSms</c>).</summary>
    DebtSmsSend = 3
}

/// <summary>
/// Customer debtors/creditors page: one row per idempotent mutation or preview. <see cref="Key"/> is unique per
/// tenant + kind (the actor is part of the key), so a retry with the same key finds the original result instead of
/// repeating the work; <see cref="PayloadHash"/> detects the same key reused with a different payload.
/// Written in the same transaction as the work it records.
/// </summary>
public class CustomerBalanceOperation : BaseEntity
{
    public CustomerBalanceOperationKinds Kind { get; set; }
    public string Key { get; set; }
    public string PayloadHash { get; set; }
    /// <summary>JSON snapshot (preview: selected families, template, recipients, amounts).</summary>
    public string PayloadJson { get; set; }
    /// <summary>JSON of the committed result returned for an identical retry.</summary>
    public string ResultJson { get; set; }
    public DateTime? ExpiresAt { get; set; }
}
