using System.Text.RegularExpressions;
using Studio.Application.Features.Contracts;

namespace Studio.Application.Features.Invoices.Templates;

/// <summary>A value placed on the invoice. x/y/w/h are fractions of the page; size is in points on the chosen paper.</summary>
public class InvoiceFieldBox
{
    public string Key { get; set; }
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    public double Size { get; set; } = 11;
    public bool Bold { get; set; }
    public string Color { get; set; } = "#000000";
    /// <summary>right | center | left</summary>
    public string Align { get; set; } = "right";
    /// <summary>auto (the studio's unit) | toman | rial</summary>
    public string Currency { get; set; } = "auto";
    public bool ShowUnit { get; set; }
    public bool Separator { get; set; } = true;
    /// <summary>Fixed text of the signature / stamp field.</summary>
    public string Text { get; set; }
}

public class InvoiceTableColumn
{
    /// <summary>index | title | qty | price | total</summary>
    public string Key { get; set; }
    /// <summary>Share of the table width.</summary>
    public double W { get; set; }
    public string Align { get; set; } = "center";
}

/// <summary>The rows area of the items table; a row is <c>H / MaxRows</c> high.</summary>
public class InvoiceItemsTable
{
    public double X { get; set; }
    public double Y { get; set; }
    public double W { get; set; }
    public double H { get; set; }
    public int MaxRows { get; set; } = 10;
    public double Size { get; set; } = 10;
    public bool Bold { get; set; }
    public string Color { get; set; } = "#000000";
    public string Currency { get; set; } = "auto";
    public bool Separator { get; set; } = true;
    /// <summary>First column is the right-most one (RTL).</summary>
    public List<InvoiceTableColumn> Columns { get; set; } = new();
}

public class InvoiceLayout
{
    public List<InvoiceFieldBox> Fields { get; set; } = new();
    public InvoiceItemsTable Table { get; set; }
}

public static class InvoiceTemplateRules
{
    public const int MaxImageBytes = 8 * 1024 * 1024;
    public const int MaxFields = 80;
    public const int MaxRows = 60;

    public static readonly string[] PaperSizes = ["A4", "A5"];
    public static readonly string[] Orientations = ["portrait", "landscape"];
    public static readonly string[] Columns = ["index", "title", "qty", "price", "total"];
    private static readonly string[] Aligns = ["right", "center", "left"];
    private static readonly string[] Currencies = ["auto", "toman", "rial"];
    private static readonly Regex HexColor = new("^#[0-9a-fA-F]{6}$", RegexOptions.Compiled);

    private static ContractFieldDto F(string key, string label, string group, string type = "text")
        => new() { Key = key, Label = label, Group = group, Type = type };

    /// <summary>Label of a field the contract catalog already has, so both editors name it the same way.</summary>
    private static ContractFieldDto Shared(string key, string group, string label = null)
    {
        var def = ContractFieldCatalog.Find(key);
        return F(key, label ?? def.Label, group, def.Type);
    }

    private const string Studio = "آتلیه", Invoice = "فاکتور", Customer = "مشتری", Project = "پروژه", Money = "مبالغ", Other = "سایر";

    public static readonly IReadOnlyList<ContractFieldDto> Fields =
    [
        Shared("studio.name", Studio), F("studio.logo", "لوگوی آتلیه", Studio, "image"),
        Shared("studio.phone", Studio), Shared("studio.address", Studio),
        F("invoice.number", "شماره فاکتور", Invoice), F("invoice.date", "تاریخ فاکتور", Invoice, "date"),
        Shared("customer.title", Customer), F("customer.phone", "تلفن مشتری", Customer), F("customer.address", "نشانی مشتری", Customer),
        Shared("father.fullName", Customer), Shared("father.mobile", Customer),
        Shared("mother.fullName", Customer), Shared("mother.mobile", Customer),
        Shared("children.names", Customer),
        Shared("project.title", Project), Shared("project.types", Project), Shared("project.code", Project),
        Shared("project.date", Project), Shared("session.main.date", Project),
        F("invoice.subtotal", "جمع اقلام", Money, "money"), F("invoice.discount", "تخفیف", Money, "money"),
        F("invoice.tax", "مالیات", Money, "money"), F("invoice.payable", "مبلغ نهایی", Money, "money"),
        F("finance.paid", "پرداخت‌شده", Money, "money"), F("finance.balance", "مانده این فاکتور", Money, "money"),
        F("invoice.totalWords", "مبلغ نهایی به حروف", Money),
        F("invoice.notes", "توضیحات فاکتور", Other), F("sign.area", "امضا / مهر (متن دلخواه)", Other, "static")
    ];

    private static readonly HashSet<string> Keys = Fields.Select(f => f.Key).ToHashSet();

    public static bool IsValidKey(string key)
        => key != null && (Keys.Contains(key)
                           || key.StartsWith(ContractFieldCatalog.TagFamilyPrefix) && ContractFieldCatalog.IsDynamicKey(key));

    /// <summary>Returns a Persian error, or null when the layout can be stored.</summary>
    public static string Validate(InvoiceLayout layout)
    {
        if (layout?.Fields is null) return "چیدمان قالب ارسال نشده است";
        if (layout.Fields.Count > MaxFields) return "تعداد فیلدهای روی قالب بیش از حد است";
        foreach (var f in layout.Fields)
        {
            if (f is null || !IsValidKey(f.Key)) return "یکی از فیلدهای قالب معتبر نیست";
            if (!InPage(f.X, f.Y, f.W, f.H)) return "یکی از فیلدها بیرون از صفحه است";
            if (!Style(f.Size, f.Color) || !Aligns.Contains(f.Align) || !Currencies.Contains(f.Currency) || f.Text?.Length > 200)
                return "تنظیمات نمایش یکی از فیلدها معتبر نیست";
        }

        if (layout.Table is not { } t) return null;
        if (!InPage(t.X, t.Y, t.W, t.H)) return "جدول اقلام بیرون از صفحه است";
        if (t.MaxRows is < 1 or > MaxRows) return $"تعداد ردیف جدول باید بین ۱ تا {ContractFormatter.ToPersianDigits(MaxRows.ToString())} باشد";
        if (!Style(t.Size, t.Color) || !Currencies.Contains(t.Currency)) return "تنظیمات نمایش جدول معتبر نیست";
        if (t.Columns is null || t.Columns.Count == 0) return "برای جدول اقلام حداقل یک ستون انتخاب کنید";
        if (t.Columns.Any(c => c is null || !Columns.Contains(c.Key) || !Aligns.Contains(c.Align) || !(c.W > 0 && c.W <= 1))
            || t.Columns.Select(c => c.Key).Distinct().Count() != t.Columns.Count)
            return "ستون‌های جدول اقلام معتبر نیست";
        return null;
    }

    private static bool Style(double size, string color) => size is >= 5 and <= 80 && color != null && HexColor.IsMatch(color);

    // Comparisons are false for NaN, so a broken number never passes.
    private static bool InPage(double x, double y, double w, double h)
        => x >= 0 && y >= 0 && w > 0 && h > 0 && x + w <= 1.0005 && y + h <= 1.0005;

    /// <summary>Type and pixel size from the file's own header — the file name and client content type are not trusted.</summary>
    public static bool TryReadImage(byte[] b, out string contentType, out int width, out int height)
    {
        contentType = null; width = height = 0;
        if (b is null || b.Length < 24) return false;

        if (b.AsSpan(0, 8).SequenceEqual((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])
            && b.AsSpan(12, 4).SequenceEqual("IHDR"u8))
        {
            contentType = "image/png";
            width = b[16] << 24 | b[17] << 16 | b[18] << 8 | b[19];
            height = b[20] << 24 | b[21] << 16 | b[22] << 8 | b[23];
            return width > 0 && height > 0;
        }

        if (b[0] != 0xFF || b[1] != 0xD8 || b[2] != 0xFF) return false;
        var i = 2;
        while (i + 9 < b.Length)
        {
            if (b[i] != 0xFF) return false;
            var marker = b[i + 1];
            if (marker == 0xFF) { i++; continue; }
            if (marker is 0x01 or >= 0xD0 and <= 0xD9) { i += 2; continue; }
            // SOF0..SOF15 carry the size; C4 (Huffman), C8 and CC are not frame headers.
            if (marker is >= 0xC0 and <= 0xCF && marker is not (0xC4 or 0xC8 or 0xCC))
            {
                contentType = "image/jpeg";
                height = b[i + 5] << 8 | b[i + 6];
                width = b[i + 7] << 8 | b[i + 8];
                return width > 0 && height > 0;
            }
            i += 2 + (b[i + 2] << 8 | b[i + 3]);
        }
        return false;
    }
}
