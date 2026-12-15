namespace Studio.Application.Features.Contracts;

public class ContractFieldDef
{
    public string Key { get; set; }
    /// <summary>نام فارسی برچسب در Word: <c>{{نام_داماد}}</c>.</summary>
    public string Tag { get; set; }
    public string Label { get; set; }
    public string Group { get; set; }
    /// <summary>text | money | number | date | time | list</summary>
    public string Type { get; set; }
    public string Example { get; set; }
}

/// <summary>کاتالوگ فیلدهای سامانه که در قرارداد جایگزین می‌شوند + راه پیدا کردن کلید از روی نام برچسب.</summary>
public static class ContractFieldCatalog
{
    public const string TagFamilyPrefix = "tag.family.";
    public const string TagProjectPrefix = "tag.project.";
    public const string ItemCountPrefix = "item.count:";
    public const string ItemPricePrefix = "item.price:";

    private static ContractFieldDef F(string key, string tag, string label, string group, string type = "text", string example = null)
        => new() { Key = key, Tag = tag, Label = label, Group = group, Type = type, Example = example };

    private static readonly List<ContractFieldDef> All = Build();

    /// <summary>زیرفیلدهای فهرست اقلام (فقط داخل ردیف تکرارشونده‌ی جدول)؛ در انتخاب‌گر نمایش داده نمی‌شوند.</summary>
    public static readonly IReadOnlyDictionary<string, string> ItemColumns = new Dictionary<string, string>
    {
        ["عنوان"] = "title", ["تعداد"] = "count", ["نرخ"] = "price", ["جمع"] = "total", ["توضیح"] = "desc"
    };

    private static List<ContractFieldDef> Build()
    {
        var l = new List<ContractFieldDef>
        {
            F("studio.name", "نام_آتلیه", "نام آتلیه", "آتلیه"),
            F("studio.address", "نشانی_آتلیه", "نشانی آتلیه", "آتلیه"),
            F("studio.phone", "تلفن_آتلیه", "تلفن آتلیه", "آتلیه"),
        };
        void Person(string prefix, string word, string group)
        {
            l.Add(F(prefix + ".fullName", "نام_" + word, "نام و نام خانوادگی " + word, group, "text", "علی رضایی"));
            l.Add(F(prefix + ".mobile", "موبایل_" + word, "موبایل " + word, group, "text", "09121234567"));
            l.Add(F(prefix + ".phone", "تلفن_" + word, "تلفن " + word, group));
            l.Add(F(prefix + ".address", "نشانی_" + word, "نشانی " + word, group));
            l.Add(F(prefix + ".birthDate", "تاریخ_تولد_" + word, "تاریخ تولد " + word, group, "date", "1370/05/12"));
        }
        Person("groom", "داماد", "داماد (بلوک «آقا»)");
        Person("bride", "عروس", "عروس (بلوک «خانم»)");
        Person("father", "پدر", "پدر (بلوک «آقا»)");
        Person("mother", "مادر", "مادر (بلوک «خانم»)");
        l.AddRange(
        [
            F("child.fullName", "نام_کودک", "نام کودک", "کودک"),
            F("child.birthDate", "تاریخ_تولد_کودک", "تاریخ تولد کودک", "کودک", "date"),
            F("child.age", "سن_کودک", "سن کودک", "کودک"),
            F("children.names", "نام_فرزندان", "نام همه فرزندان", "کودک"),
            F("customer.title", "نام_مشتری", "عنوان مشتری (خانواده)", "مشتری"),
            F("project.code", "کد_پروژه", "کد پروژه", "پروژه"),
            F("project.title", "عنوان_پروژه", "عنوان پروژه", "پروژه"),
            F("project.types", "نوع_پروژه", "نوع پروژه", "پروژه"),
            F("project.date", "تاریخ_پروژه", "تاریخ ثبت پروژه", "پروژه", "date"),
            F("session.main.date", "تاریخ_مراسم", "تاریخ مراسم", "مراسم", "date"),
            F("session.main.startTime", "ساعت_شروع", "ساعت شروع مراسم", "مراسم", "time"),
            F("session.main.endTime", "ساعت_پایان", "ساعت پایان مراسم", "مراسم", "time"),
            F("session.main.location", "مکان_مراسم", "مکان مراسم", "مراسم"),
            F("session.main.hall", "تالار", "تالار", "مراسم"),
            F("session.formality.date", "تاریخ_فرمالیته", "تاریخ فرمالیته", "مراسم", "date"),
            F("session.formality.location", "لوکیشن_فرمالیته", "لوکیشن فرمالیته", "مراسم"),
            F("items", "اقلام", "اقلام فاکتور (جدول)", "فاکتور", "list"),
            F("invoice.total", "جمع_کل", "جمع کل فاکتورها", "فاکتور و مالی", "money"),
            F("invoice.discount", "تخفیف", "تخفیف", "فاکتور و مالی", "money"),
            F("invoice.tax", "مالیات", "مالیات", "فاکتور و مالی", "money"),
            F("invoice.payable", "مبلغ_قرارداد", "مبلغ قابل پرداخت (مبلغ قرارداد)", "فاکتور و مالی", "money"),
            F("finance.paid", "پیش_پرداخت", "مبلغ پرداخت‌شده (پیش‌پرداخت)", "فاکتور و مالی", "money"),
            F("finance.balance", "مانده_حساب", "مانده حساب", "فاکتور و مالی", "money"),
            F("finance.payTypes", "نوع_پرداخت", "نوع پرداخت", "فاکتور و مالی"),
            F("finance.cheques", "شرح_چک‌ها", "شرح چک‌ها", "فاکتور و مالی"),
            F("today", "تاریخ_امروز", "تاریخ امروز", "عمومی", "date"),
            F("user.fullName", "کاربر", "کاربر چاپ‌کننده", "عمومی"),
        ]);
        return l;
    }

    public static IReadOnlyList<ContractFieldDef> Fields => All;

    private static readonly Dictionary<string, ContractFieldDef> ByKey = All.ToDictionary(x => x.Key);
    private static readonly Dictionary<string, ContractFieldDef> ByTag = All.ToDictionary(x => Norm(x.Tag));

    /// <summary>نام‌های دیگری که در Word رایج است (مثال مستند: «مبلغ_کل») و به همان فیلد می‌رسند.</summary>
    private static readonly Dictionary<string, string> Aliases = new()
    {
        ["مبلغ_کل"] = "invoice.payable", ["مبلغ"] = "invoice.payable", ["نام_آقا"] = "groom.fullName", ["نام_خانم"] = "bride.fullName",
        ["تاریخ_عروسی"] = "session.main.date", ["مبلغ_پیش_پرداخت"] = "finance.paid", ["بیعانه"] = "finance.paid"
    };

    public static string Norm(string s)
        => (s ?? "").Replace('ي', 'ی').Replace('ك', 'ک').Replace('‌', '_').Replace(' ', '_').Trim('_').ToLowerInvariant();

    public static ContractFieldDef Find(string key) => key != null && ByKey.TryGetValue(key, out var d) ? d : null;

    /// <summary>نام برچسب (فارسی یا کلید انگلیسی مثل Groom.FullName) → تعریف فیلد.</summary>
    public static ContractFieldDef FindByTag(string tag)
    {
        if (string.IsNullOrWhiteSpace(tag)) return null;
        if (ByTag.TryGetValue(Norm(tag), out var d)) return d;
        if (Aliases.TryGetValue(Norm(tag), out var aliasKey)) return Find(aliasKey);
        return All.FirstOrDefault(x => x.Key.Equals(tag.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>نام برچسب فیلد «تگ مشتری/پروژه» در Word.</summary>
    public static string DynamicTagName(string key)
        => key.StartsWith(TagFamilyPrefix) ? "تگ_مشتری_" + key[TagFamilyPrefix.Length..]
         : key.StartsWith(TagProjectPrefix) ? "تگ_پروژه_" + key[TagProjectPrefix.Length..] : null;

    /// <summary>کلید پویای تگ را از روی نام برچسب برمی‌گرداند (یا null).</summary>
    public static string DynamicKeyOfTag(string tag)
    {
        var n = Norm(tag);
        if (n.StartsWith("تگ_مشتری_") && long.TryParse(n["تگ_مشتری_".Length..], out var f)) return TagFamilyPrefix + f;
        if (n.StartsWith("تگ_پروژه_") && long.TryParse(n["تگ_پروژه_".Length..], out var p)) return TagProjectPrefix + p;
        return null;
    }

    public static bool IsDynamicKey(string key)
        => key != null && (key.StartsWith(TagFamilyPrefix) || key.StartsWith(TagProjectPrefix))
           && long.TryParse(key[(key.StartsWith(TagFamilyPrefix) ? TagFamilyPrefix.Length : TagProjectPrefix.Length)..], out _);

    public static string TypeOf(string key)
        => IsDynamicKey(key) ? "text"
         : key != null && (key.StartsWith(ItemCountPrefix)) ? "number"
         : key != null && key.StartsWith(ItemPricePrefix) ? "money"
         : Find(key)?.Type;

    /// <summary>کلید معتبر برای نگاشت (کاتالوگ، تگ پویا یا فیلد ردیف ثابت).</summary>
    public static bool IsValidKey(string key)
        => Find(key) != null && Find(key).Type != "list" || IsDynamicKey(key)
           || key != null && (key.StartsWith(ItemCountPrefix) || key.StartsWith(ItemPricePrefix)) && key.Length > ItemCountPrefix.Length;
}
