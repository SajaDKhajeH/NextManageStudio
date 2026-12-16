using System.Text.Json.Serialization;

namespace Studio.Application.Features.Contracts;

/// <summary>یک جای خالی پیدا شده در فایل Word: برچسب <c>{{...}}</c> یا نقطه‌چین.</summary>
public class ContractSlot
{
    public string SlotId { get; set; }
    /// <summary>tag | dots | table</summary>
    public string Kind { get; set; }
    public string Original { get; set; }
    public string Label { get; set; }
    public string Context { get; set; }
    public string SuggestedKey { get; set; }
    public double Confidence { get; set; }
    public string Format { get; set; }
    /// <summary>ستون‌های جدول خدمات (فقط kind=table).</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<ContractTableColumn> Columns { get; set; }

    /// <summary>برای تشخیص: نام برچسب و آرگومان آن (فقط kind=tag).</summary>
    [JsonIgnore] public string TagName { get; set; }
    [JsonIgnore] public string TagArg { get; set; }
    /// <summary>برای تشخیص: متن پیش از جای خالی (چند پاراگراف قبل هم) تا نزدیک‌ترین «آقای/خانم/...» پیدا شود.</summary>
    [JsonIgnore] public string TextBefore { get; set; }
}

public class ContractPart
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string Text { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string SlotId { get; set; }
}

public class ContractCell { public List<ContractPart> Parts { get; set; } = new(); }

public class ContractBlock
{
    /// <summary>p | table</summary>
    public string Type { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<ContractPart> Parts { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<List<ContractCell>> Rows { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string TableSlotId { get; set; }
}

public class ContractAnalysisResult
{
    public List<ContractBlock> Blocks { get; set; } = new();
    public List<ContractSlot> Slots { get; set; } = new();
    /// <summary>table | end | none — صفحه ویرایش آن را از داخل همین شیء می‌خواند.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string InvoicePlacement { get; set; }
}

/// <summary>مقدارگیر برای چاپ: engine فقط برچسب‌ها را پیدا می‌کند و مقدار را از این‌جا می‌پرسد.</summary>
public class ContractRenderContext
{
    /// <summary>(نام برچسب، آرگومان) → متن؛ null/خالی یعنی داده‌ای نیست و نقطه‌چین چاپ شود.</summary>
    public Func<string, string, string> Scalar { get; init; }
    /// <summary>نام فهرست (مثل «اقلام») → یک مقدارگیر برای هر ردیف.</summary>
    public Func<string, IReadOnlyList<Func<string, string, string>>> Rows { get; init; }
    /// <summary>فاکتورهای پروژه، قدیمی‌ترین اول.</summary>
    public IReadOnlyList<ContractInvoicePrint> Invoices { get; init; } = [];
    /// <summary>جدول‌هایی از قالب که با فاکتورها پر می‌شوند.</summary>
    public IReadOnlyList<ContractInvoiceTableTarget> InvoiceTables { get; init; } = [];
    public bool AppendInvoicesAtEnd { get; init; }
}

/// <summary>پورت پردازش Word (پیاده‌سازی در Infrastructure با OpenXml).</summary>
public interface IContractDocumentEngine
{
    /// <summary>اعتبارسنجی فایل (docx، حجم، ماکرو، zip bomb) و پیدا کردن جاهای خالی.</summary>
    Result<ContractAnalysisResult> Analyze(byte[] docx);
    /// <summary>هر slot که در <paramref name="replacements"/> هست با متن داده‌شده عوض می‌شود (رشته خالی = حذف).</summary>
    byte[] BuildTagged(byte[] docx, IReadOnlyDictionary<string, string> replacements);
    byte[] Render(byte[] tagged, ContractRenderContext context);
}

/// <summary>پورت تبدیل Word به PDF (LibreOffice headless).</summary>
public interface IContractPdfConverter
{
    Task<Result<byte[]>> ConvertAsync(byte[] docx, CancellationToken ct);
}
