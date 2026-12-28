using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerBalances;

// Customer debtors / creditors page (CustomerBalances.aspx). One row per family. Debt = Σ(BedPrice − BesPrice) of the
// family's ledger rows (FamilyLedger.Net — the number the whole system already calls the customer's debt): > 0 debtor,
// < 0 creditor, 0 is not listed. Money is in the tenant unit, whole numbers.

public class CustomerBalanceTagDto { public long Id { get; set; } public string Title { get; set; } public string GroupTitle { get; set; } }

public class CustomerBalanceRowDto
{
    public long FamilyId { get; set; }
    public string CustomerName { get; set; }
    public string FatherMobile { get; set; }
    public string MotherMobile { get; set; }
    public List<CustomerBalanceTagDto> Tags { get; set; } = [];
    public string LastScheduleDate { get; set; }
    public string LastProjectDate { get; set; }
    public string LastPaymentDate { get; set; }
    public long? LastPaymentAmount { get; set; }
    /// <summary><c>debtor</c> | <c>creditor</c>.</summary>
    public string Status { get; set; }
    /// <summary>Absolute amount of the net balance.</summary>
    public long BalanceAmount { get; set; }
    /// <summary>What a cash refund may take now (<see cref="FamilyLedger.UsableFreeCredit"/>); 0 for a debtor.</summary>
    public long RefundableAmount { get; set; }
    public bool CanReceive { get; set; }
    public bool CanRefund { get; set; }
    /// <summary>Opaque token of the ledger state; changes whenever a row or allocation of the family changes.</summary>
    public string BalanceVersion { get; set; }
}

public class CustomerBalanceSummaryDto
{
    public long DebtTotal { get; set; }
    public long CreditTotal { get; set; }
    public int DebtorCount { get; set; }
    public int CreditorCount { get; set; }
}

public class CustomerBalanceListDto
{
    public string Currency { get; set; }
    public string AsOfShamsi { get; set; }
    public int TotalCount { get; set; }
    public CustomerBalanceSummaryDto Summary { get; set; }
    public CustomerBalancePermissionsDto Permissions { get; set; }
    public List<CustomerBalanceRowDto> Items { get; set; } = [];
}

public class CustomerBalancePermissionsDto { public bool CanSendDebtSms { get; set; } }

/// <summary>The filter shared by Search, Select and the SMS preview.</summary>
public class CustomerBalanceFilter
{
    public string Search { get; set; }
    public long? FamilyId { get; set; }
    public string RegisteredFrom { get; set; }
    public string RegisteredTo { get; set; }
    public List<long> TagIds { get; set; }
    /// <summary>Strictly greater than; implies debtors only.</summary>
    public decimal? MinDebtExclusive { get; set; }
    /// <summary><c>all</c> | <c>debtor</c> | <c>creditor</c>.</summary>
    public string Status { get; set; } = "all";
    public string Sort { get; set; } = "debtDesc";
}

/// <summary>A filter validated and converted to what the database query needs.</summary>
public sealed class CustomerBalanceCriteria
{
    public string Text { get; init; }
    public string MobileDigits { get; init; }
    public long? FamilyId { get; init; }
    public DateTime? RegisteredFrom { get; init; }
    /// <summary>Exclusive upper bound (the day after the inclusive "to" day).</summary>
    public DateTime? RegisteredToExclusive { get; init; }
    public long[] TagIds { get; init; } = [];
    public decimal? MinDebtExclusive { get; init; }
    public string Status { get; init; }
    public string Sort { get; init; }
}

public static class CustomerBalanceRules
{
    public const int MaxSelection = 500;
    public const int MaxSearchLength = 100;
    public const int MaxTags = 50;
    public const decimal MaxAmount = 9_000_000_000_000_000m; // JS safe-integer range

    public static readonly string[] Statuses = ["all", "debtor", "creditor"];
    public static readonly string[] Sorts = ["debtDesc", "creditDesc", "lastPaymentDesc", "lastPaymentAsc", "nameAsc"];

    /// <summary>Digits to ASCII, Arabic yeh/kaf to Persian, zero-width/NBSP to space, runs of spaces collapsed.</summary>
    public static string NormalizeText(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return null;
        var t = text.ToEnglishNumber().Replace('ي', 'ی').Replace('ك', 'ک').Replace('‌', ' ').Replace(' ', ' ');
        t = string.Join(' ', t.Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return t.Length == 0 ? null : t;
    }

    public static Result<CustomerBalanceCriteria> Validate(CustomerBalanceFilter f)
    {
        f ??= new CustomerBalanceFilter();
        var status = string.IsNullOrWhiteSpace(f.Status) ? "all" : f.Status;
        var sort = string.IsNullOrWhiteSpace(f.Sort) ? "debtDesc" : f.Sort;
        if (!Statuses.Contains(status))
            return Result<CustomerBalanceCriteria>.Invalid("وضعیت نامعتبر است");
        if (!Sorts.Contains(sort))
            return Result<CustomerBalanceCriteria>.Invalid("مرتب‌سازی نامعتبر است");
        if (f.Search != null && f.Search.Length > MaxSearchLength)
            return Result<CustomerBalanceCriteria>.Invalid("متن جستجو بیش از حد طولانی است");
        if (f.FamilyId is <= 0)
            return Result<CustomerBalanceCriteria>.Invalid("مشتری نامعتبر است");
        var tags = (f.TagIds ?? []).Distinct().ToArray();
        if (tags.Length > MaxTags || tags.Any(x => x <= 0))
            return Result<CustomerBalanceCriteria>.Invalid("برچسب‌های انتخاب‌شده نامعتبر است");

        decimal? min = f.MinDebtExclusive;
        if (min is < 0 || min > MaxAmount || min != null && min != decimal.Truncate(min.Value))
            return Result<CustomerBalanceCriteria>.Invalid("حداقل بدهی باید عدد صحیح و نامنفی باشد");
        if (status == "creditor")
            min = null; // meaningless for creditors: cleared, as the page does
        else if (min != null)
            status = "debtor"; // "more than X owed" can only mean debtors

        var from = ParseDay(f.RegisteredFrom, out var fromOk);
        var to = ParseDay(f.RegisteredTo, out var toOk);
        if (!fromOk || !toOk)
            return Result<CustomerBalanceCriteria>.Invalid("تاریخ ثبت‌نام معتبر نیست");
        if (from != null && to != null && from > to)
            return Result<CustomerBalanceCriteria>.Invalid("بازه‌ی تاریخ ثبت‌نام معتبر نیست");

        var text = NormalizeText(f.Search);
        var stripped = text?.Replace(" ", "").Replace("-", "").Replace("+", "");
        var digits = stripped is { Length: >= 3 } && stripped.All(char.IsAsciiDigit) ? stripped.TrimStart('0') : null;
        if (string.IsNullOrEmpty(digits))
            digits = null;

        return Result<CustomerBalanceCriteria>.Ok(new CustomerBalanceCriteria
        {
            Text = text,
            MobileDigits = digits,
            FamilyId = f.FamilyId,
            RegisteredFrom = from,
            RegisteredToExclusive = to?.AddDays(1),
            TagIds = tags,
            MinDebtExclusive = min,
            Status = status,
            Sort = sort
        });
    }

    /// <summary>Real Jalali calendar day (leap years included) → local midnight; blank = no bound.</summary>
    private static DateTime? ParseDay(string value, out bool ok)
    {
        ok = true;
        var s = NormalizeText(value);
        if (s == null)
            return null;
        var parts = s.Split('/');
        if (parts.Length == 3 && parts[0].Length == 4 && int.TryParse(parts[0], out var y) && int.TryParse(parts[1], out var m)
            && int.TryParse(parts[2], out var d))
        {
            try
            {
                return new PersianCalendar().ToDateTime(y, m, d, 0, 0, 0, 0);
            }
            catch (ArgumentOutOfRangeException)
            {
            }
        }
        ok = false;
        return null;
    }

    public static string Status(decimal net) => net > 0 ? "debtor" : "creditor";

    /// <summary>
    /// Token of the ledger state the page showed. Any new row, allocation or voiding changes it, so an operation
    /// prepared on stale data is detected (and a retry of the same operation is recognised by its request key instead).
    /// </summary>
    public static string BalanceVersion(FamilyLedger ledger)
    {
        var rows = ledger.Rows;
        var text = string.Join('|', ledger.FamilyId, ledger.Net, ledger.UsableFreeCredit, rows.Count,
            rows.Count == 0 ? 0 : rows.Max(r => r.Id), rows.Count(r => r.IsVoided),
            ledger.Allocations.Count, ledger.Allocations.Sum(a => a.Amount), ledger.Allocations.Count == 0 ? 0 : ledger.Allocations.Max(a => a.Id));
        return Hash(text)[..32];
    }

    public static string Hash(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

    public static string CurrencyLabel(bool isToman) => isToman ? "تومان" : "ریال";

    public static long Whole(decimal value) => (long)decimal.Truncate(value);
}
