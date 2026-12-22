namespace Studio.Application.Features.Site.BankAccounts;

/// <summary>A fund/bank item with what the site knows of it. Numbers are masked; the full values come from <c>GetBankAccountQuery</c>.</summary>
public class BankAccountListItemDto
{
    public long ItemId { get; set; }
    public string Title { get; set; }
    public bool ItemActive { get; set; }
    public bool HasDetails { get; set; }
    public string OwnerName { get; set; }
    public string CardMasked { get; set; }
    public string ShebaMasked { get; set; }
    public bool ShownOnSite { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

/// <summary>Full numbers, returned only when one account is asked for explicitly.</summary>
public class BankAccountDto
{
    public long ItemId { get; set; }
    public string Title { get; set; }
    public string OwnerName { get; set; }
    public string CardNumber { get; set; }
    public string Sheba { get; set; }
    public bool ShownOnSite { get; set; }
}

public class BankAccountChangeDto
{
    public DateTime ChangedAtUtc { get; set; }
    public long ChangedByUserId { get; set; }
    public string ChangedByName { get; set; }
    public string ImpersonatedBy { get; set; }
    public bool IsNew { get; set; }
    public string OldOwnerName { get; set; }
    public string OldCardMasked { get; set; }
    public string OldShebaMasked { get; set; }
    public bool? OldShownOnSite { get; set; }
    public string NewOwnerName { get; set; }
    public string NewCardMasked { get; set; }
    public string NewShebaMasked { get; set; }
    public bool NewShownOnSite { get; set; }
}
