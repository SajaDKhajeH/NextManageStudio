namespace Studio.Domain.Entities;

/// <summary>
/// The card and IBAN a customer pays a deposit to, for one fund/bank item (<see cref="Item"/> of category FundAndBank).
/// A wrong number sends a customer's money to someone else, so every change is kept in <see cref="BankAccountChange"/>.
/// </summary>
public class BankAccountProfile : ITenantOwned
{
    public const int OwnerMaxLength = 110;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The fund/bank item. One profile per item.</summary>
    public long ItemId { get; set; }
    public string OwnerName { get; set; }
    /// <summary>16 digits, or <c>null</c>.</summary>
    public string CardNumber { get; set; }
    /// <summary><c>IR</c> + 24 digits, or <c>null</c>.</summary>
    public string Sheba { get; set; }
    /// <summary>Offered to customers of the booking website.</summary>
    public bool ShownOnSite { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

/// <summary>One edit of a <see cref="BankAccountProfile"/>: who, when and the full previous and new values.</summary>
public class BankAccountChange : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long ItemId { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public long ChangedByUserId { get; set; }
    /// <summary>The platform admin who acted as the user, when the change came from a support session.</summary>
    public string ImpersonatedBy { get; set; }

    /// <summary>Previous values; all <c>null</c> when the account was created.</summary>
    public string OldOwnerName { get; set; }
    public string OldCardNumber { get; set; }
    public string OldSheba { get; set; }
    public bool? OldShownOnSite { get; set; }

    public string NewOwnerName { get; set; }
    public string NewCardNumber { get; set; }
    public string NewSheba { get; set; }
    public bool NewShownOnSite { get; set; }
}
