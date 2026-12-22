using System.Globalization;
using System.Text.RegularExpressions;

namespace Studio.Application.Features.Contracts;

public class ContractTableColumn
{
    public int Index { get; set; }
    public string Header { get; set; }
    public string SuggestedColumn { get; set; }
}

public class ContractColumnMapping
{
    public int Index { get; set; }
    public string Header { get; set; }
    /// <summary>یکی از <see cref="ContractInvoiceTables.Columns"/> یا null (خانه خالی می‌ماند).</summary>
    public string Column { get; set; }
}

/// <summary>جدولی از قالب که برای هر فاکتور یک بار تکرار می‌شود.</summary>
public class ContractInvoiceTableTarget
{
    /// <summary>شماره جدول (از صفر) بین جدول‌های سطح اول بدنه سند.</summary>
    public int TableIndex { get; init; }
    public IReadOnlyList<ContractColumnMapping> Columns { get; init; } = [];
    public bool ShowTotals { get; init; }
}

public class ContractInvoiceTotal
{
    public string Label { get; init; }
    public string Value { get; init; }
}

/// <summary>یک فاکتور آماده چاپ: همه مقدارها قالب‌بندی شده‌اند.</summary>
public class ContractInvoicePrint
{
    public string Heading { get; init; }
    /// <summary>هر ردیف: نام ستون → متن.</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, string>> Lines { get; init; } = [];
    public IReadOnlyList<ContractInvoiceTotal> Totals { get; init; } = [];
}

/// <summary>مقدارهای خام یک فاکتور پروژه.</summary>
public class ContractInvoiceData
{
    public int Number { get; init; }
    public string Date { get; init; }
    public decimal Sum { get; init; }
    public decimal Discount { get; init; }
    public decimal Tax { get; init; }
    public List<ContractInvoiceLine> Lines { get; init; } = new();
}

public class ContractInvoiceLine
{
    public string Title { get; init; }
    public int Count { get; init; }
    public decimal UnitPrice { get; init; }
    public decimal Total { get; init; }
    public string Description { get; init; }
}

/// <summary>قاعده‌های «فاکتورهای پروژه در قرارداد»: تشخیص جدول خدمات، حدس ستون‌ها و محل چاپ.</summary>
public static partial class ContractInvoiceTables
{
    public const string SlotPrefix = "table:";
    public const string Mode = "invoices";
    public const string Kind = "table";

    public const string PlacementTable = "table";
    public const string PlacementEnd = "end";
    public const string PlacementNone = "none";

    public static readonly IReadOnlySet<string> Columns =
        new HashSet<string> { "rowNo", "title", "count", "unitPrice", "discount", "total", "description" };

    // همان ترتیب و الگوهای صفحه ویرایش (contract-template-editor-v1.js: guessColumn)
    private static readonly (string Column, Regex Pattern)[] Guesses =
    [
        ("rowNo", new Regex("ردیف|شماره")),
        ("discount", new Regex("تخفیف")),
        ("total", new Regex("جمع|مبلغ کل|مبلغ نهایی")),
        ("unitPrice", new Regex("فی|نرخ|قیمت|مبلغ واحد")),
        ("count", new Regex("تعداد|مقدار|عدد")),
        ("description", new Regex("توضیح")),
        ("title", new Regex("شرح|خدمات|عنوان|نوع|محصول|کالا|سرویس")),
    ];

    [GeneratedRegex(@"\s+")]
    private static partial Regex Spaces();

    [GeneratedRegex(@"^[\d.…_\-–]+$")]
    private static partial Regex Filler();

    public static string GuessColumn(string header)
    {
        var h = Spaces().Replace((header ?? "").Replace('ي', 'ی').Replace('ك', 'ک'), " ");
        return Guesses.FirstOrDefault(g => g.Pattern.IsMatch(h)).Column;
    }

    /// <summary>خانه خالی، یا فقط شماره ردیف / نقطه‌چین.</summary>
    public static bool IsBlankCell(string text)
    {
        var t = (text ?? "").Trim();
        return t.Length == 0 || Filler().IsMatch(t);
    }

    public static bool TryTableIndex(string slotId, out int index)
    {
        index = -1;
        return slotId != null && slotId.StartsWith(SlotPrefix, StringComparison.Ordinal)
               && int.TryParse(slotId.AsSpan(SlotPrefix.Length), NumberStyles.None, CultureInfo.InvariantCulture, out index);
    }

    private static string CellText(ContractCell cell) => string.Concat(cell.Parts.Select(p => p.Text)).Trim();

    public static List<string> Headers(List<List<ContractCell>> rows)
        => rows is { Count: > 0 } ? rows[0].Select(CellText).ToList() : [];

    public static ContractSlot NewSlot(int tableIndex, IReadOnlyList<string> headers)
    {
        var columns = headers.Select((h, i) => new ContractTableColumn { Index = i, Header = h, SuggestedColumn = GuessColumn(h) }).ToList();
        return new ContractSlot
        {
            SlotId = SlotPrefix + tableIndex, Kind = Kind, Label = "جدول خدمات", Original = "",
            Context = string.Join(" | ", headers), SuggestedKey = Mode, Columns = columns,
            Confidence = columns.Count(c => c.SuggestedColumn != null) >= 3 ? 0.85 : 0.6
        };
    }

    /// <summary>جدول خدمات: ردیف عنوان آشنا + ردیف‌های بعدی بیشتر خالی.</summary>
    public static ContractSlot Detect(int tableIndex, List<List<ContractCell>> rows)
    {
        if (rows is not { Count: >= 2 }) return null;
        var body = rows.Skip(1).SelectMany(r => r).ToList();
        if (body.Count == 0 || body.Count(c => IsBlankCell(CellText(c))) < body.Count * 0.7) return null;
        var headers = Headers(rows);
        return headers.Count(h => GuessColumn(h) != null) >= 2 ? NewSlot(tableIndex, headers) : null;
    }

    // ---------------------------------------------------------------- print values

    public static IReadOnlyList<ContractInvoicePrint> Print(IEnumerable<ContractInvoiceData> invoices, bool isToman)
    {
        string Money(decimal v) => ContractFormatter.Money(v, "", isToman);
        string Digits(string s) => ContractFormatter.ToPersianDigits(s);

        return invoices.Select(inv =>
        {
            var totals = new List<ContractInvoiceTotal> { new() { Label = "جمع کل", Value = Money(inv.Sum) } };
            if (inv.Discount > 0) totals.Add(new ContractInvoiceTotal { Label = "تخفیف", Value = Money(inv.Discount) });
            if (inv.Tax > 0) totals.Add(new ContractInvoiceTotal { Label = "مالیات", Value = Money(inv.Tax) });
            totals.Add(new ContractInvoiceTotal { Label = "مبلغ قابل پرداخت", Value = Money(inv.Sum + inv.Tax - inv.Discount) });

            var date = ContractFormatter.Date(inv.Date, "") ?? Digits(inv.Date);
            return new ContractInvoicePrint
            {
                Heading = $"فاکتور شماره {Digits(inv.Number.ToString(CultureInfo.InvariantCulture))}"
                          + (string.IsNullOrWhiteSpace(date) ? "" : $" – تاریخ {date}"),
                Lines = inv.Lines.Select((l, i) => (IReadOnlyDictionary<string, string>)new Dictionary<string, string>
                {
                    ["rowNo"] = Digits((i + 1).ToString(CultureInfo.InvariantCulture)),
                    ["title"] = l.Title,
                    ["count"] = Digits(l.Count.ToString(CultureInfo.InvariantCulture)),
                    ["unitPrice"] = Money(l.UnitPrice),
                    // فاکتور تخفیف ردیفی ندارد؛ ستون «تخفیف» خالی می‌ماند.
                    ["discount"] = "",
                    ["total"] = Money(l.Total),
                    ["description"] = l.Description
                }).ToList(),
                Totals = totals
            };
        }).ToList();
    }
}
