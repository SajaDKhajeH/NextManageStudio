namespace Studio.Domain.Entities.Contracts;

/// <summary>قالب قرارداد مشتری (فایل Word استودیو). همیشه یک نسخه جاری دارد؛ نسخه‌های قبلی برای بازتولید چاپ‌های قدیمی می‌مانند.</summary>
public class ContractTemplate : BaseEntity
{
    public string Title { get; set; }
    public bool IsActive { get; set; } = true;
    public long? CurrentVersionId { get; set; }
    public ContractTemplateVersion CurrentVersion { get; set; }
    public ICollection<ContractTemplateProjectType> ProjectTypes { get; set; } = new List<ContractTemplateProjectType>();
    public ICollection<ContractTemplateVersion> Versions { get; set; } = new List<ContractTemplateVersion>();
}

/// <summary>نوع‌های پروژه‌ای که قالب برایشان است؛ بدون ردیف یعنی همه نوع‌ها.</summary>
public class ContractTemplateProjectType : BaseTenantEntity
{
    public long TemplateId { get; set; }
    public ContractTemplate Template { get; set; }
    public long ProjectTypeId { get; set; }
    public Item ProjectType { get; set; }
}

public class ContractTemplateVersion : BaseTenantEntity
{
    public long TemplateId { get; set; }
    public ContractTemplate Template { get; set; }
    public int VersionNo { get; set; }
    public string FileName { get; set; }
    public byte[] OriginalFile { get; set; }
    /// <summary>کپی Word که هر جای خالی تأییدشده‌اش با برچسب جایگزین شده است؛ چاپ فقط با همین کار می‌کند.</summary>
    public byte[] TaggedFile { get; set; }
    /// <summary>خروجی تحلیل (blocks و slots) برای نمایش دوباره در صفحه ویرایش.</summary>
    public string AnalysisJson { get; set; }
    /// <summary>محل فاکتورهای پروژه: table | end | none. خالی (قالب‌های قبلی) یعنی end.</summary>
    public string InvoicePlacement { get; set; }
    public ICollection<ContractTemplateField> Fields { get; set; } = new List<ContractTemplateField>();
}

public class ContractTemplateField : BaseTenantEntity
{
    public long VersionId { get; set; }
    public ContractTemplateVersion Version { get; set; }
    public string SlotId { get; set; }
    /// <summary>field | manual | skip | invoices (فقط جدول)</summary>
    public string Mode { get; set; }
    public string FieldKey { get; set; }
    public string Format { get; set; }
    public string ManualTag { get; set; }
    public string ManualLabel { get; set; }
    public string ManualDefault { get; set; }
    public bool Multiline { get; set; }
    /// <summary>فقط جدول خدمات (SlotId = table:{n}): نگاشت ستون‌ها.</summary>
    public string ColumnsJson { get; set; }
    public bool ShowTotals { get; set; }
}

/// <summary>آخرین مقدار فیلد «موقع چاپ بپرس» برای یک پروژه.</summary>
public class ContractManualValue : BaseTenantEntity
{
    public long ProjectId { get; set; }
    public string Tag { get; set; }
    public string Value { get; set; }
    public long UpdatedById { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class ContractPrintLog : BaseTenantEntity
{
    public long? ProjectId { get; set; }
    public long VersionId { get; set; }
    public ContractTemplateVersion Version { get; set; }
    public string Format { get; set; }
    public bool IsPreview { get; set; }
    public string FileName { get; set; }
    public byte[] FileData { get; set; }
    public string ValuesJson { get; set; }
}

/// <summary>فایل موقت بارگذاری‌شده‌ی صفحه ویرایش تا زمان ذخیره (۲۴ ساعت).</summary>
public class ContractAnalysisSession : BaseTenantEntity
{
    public Guid AnalysisId { get; set; }
    public string FileName { get; set; }
    public byte[] Content { get; set; }
}
