namespace Studio.Application.Features.Contracts;

/// <summary>
/// حدس فیلد سامانه برای هر جای خالی. برچسب‌های شناخته‌شده با اطمینان کامل؛ نقطه‌چین‌ها با فرهنگ مترادف فارسی.
/// اطمینان ≥ 0.8 سبز، کمتر زرد و بدون حدس قرمز می‌شود (در صفحه ویرایش).
/// </summary>
public static class ContractSlotSuggester
{
    private static readonly (string[] Words, string Person)[] PersonWords =
    [
        (["آقای", "آقا", "داماد", "زوج"], "groom"),
        (["پدر"], "father"),
        (["خانم", "عروس", "زوجه"], "bride"),
        (["مادر"], "mother"),
        (["کودک", "فرزند", "نوزاد", "بچه"], "child"),
    ];

    public static void Suggest(ContractSlot slot)
    {
        if (slot.Kind == "tag") { SuggestTag(slot); return; }
        var label = ContractFieldCatalog.Norm(slot.Label).Replace('_', ' ');
        var (key, conf) = MatchLabel(label, slot.TextBefore);
        slot.SuggestedKey = key;
        slot.Confidence = key == null ? 0 : conf;
    }

    private static void SuggestTag(ContractSlot slot)
    {
        slot.Confidence = 1;
        var name = slot.TagName;
        var fmt = ContractFormatter.ApiFormatOfToken(slot.TagArg);
        if (fmt != null) slot.Format = fmt;

        var dyn = ContractFieldCatalog.DynamicKeyOfTag(name);
        if (dyn != null) { slot.SuggestedKey = dyn; return; }
        var n = ContractFieldCatalog.Norm(name);
        if ((n == "تعداد" || n == "نرخ") && !string.IsNullOrWhiteSpace(slot.TagArg) && fmt == null)
        {
            slot.SuggestedKey = (n == "تعداد" ? ContractFieldCatalog.ItemCountPrefix : ContractFieldCatalog.ItemPricePrefix) + slot.TagArg.Trim();
            return;
        }
        var def = ContractFieldCatalog.FindByTag(name);
        if (def != null && def.Type != "list") { slot.SuggestedKey = def.Key; return; }
        slot.SuggestedKey = null; // unknown tag → the page turns it into a manual field named after the tag
        slot.Confidence = 0;
    }

    private static string PersonOf(string text)
    {
        // The LAST person word wins (nearest to the blank).
        string found = null; var best = -1;
        foreach (var (words, person) in PersonWords)
            foreach (var w in words)
            {
                var i = IndexOfWord(text, w);
                if (i > best) { best = i; found = person; }
            }
        return found;
    }

    private static int IndexOfWord(string text, string word)
    {
        var last = -1; var from = 0;
        while (from < text.Length)
        {
            var i = text.IndexOf(word, from, StringComparison.Ordinal);
            if (i < 0) break;
            var okL = i == 0 || !char.IsLetter(text[i - 1]);
            var okR = i + word.Length >= text.Length || !char.IsLetter(text[i + word.Length]);
            if (okL && okR) last = i;
            from = i + 1;
        }
        return last;
    }

    private static bool Has(string label, params string[] words) => words.Any(label.Contains);

    private static (string Key, double Conf) MatchLabel(string label, string textBefore)
    {
        if (string.IsNullOrWhiteSpace(label)) return (null, 0);

        // Fields that do not belong to a person.
        if (Has(label, "فرمالیته"))
            return (Has(label, "لوکیشن", "مکان", "محل") ? "session.formality.location" : "session.formality.date", 0.9);
        if (Has(label, "ساعت پایان", "پایان")) return ("session.main.endTime", 0.85);
        if (Has(label, "ساعت")) return ("session.main.startTime", 0.85);
        if (Has(label, "تالار", "سالن")) return ("session.main.hall", 0.85);
        if (Has(label, "پیش پرداخت", "بیعانه", "پرداخت شده", "پرداختی")) return ("finance.paid", 0.85);
        if (Has(label, "مانده", "باقی")) return ("finance.balance", 0.85);
        if (Has(label, "تخفیف")) return ("invoice.discount", 0.85);
        if (Has(label, "مالیات", "ارزش افزوده")) return ("invoice.tax", 0.85);
        if (Has(label, "جمع کل", "جمع فاکتور")) return ("invoice.total", 0.85);
        if (Has(label, "نوع پرداخت", "نحوه پرداخت", "شیوه پرداخت")) return ("finance.payTypes", 0.85);
        if (Has(label, "چک")) return ("finance.cheques", 0.8);
        if (Has(label, "مبلغ", "قیمت", "هزینه", "وجه")) return ("invoice.payable", 0.7);
        if (Has(label, "کد پروژه")) return ("project.code", 0.9);
        if (Has(label, "شماره قرارداد", "شماره پرونده", "شماره پروژه")) return ("project.code", 0.6);
        if (Has(label, "عنوان پروژه")) return ("project.title", 0.9);
        if (Has(label, "نوع پروژه", "نوع مراسم")) return ("project.types", 0.85);
        if (Has(label, "تاریخ قرارداد", "تاریخ تنظیم", "تاریخ امروز", "امروز")) return ("today", 0.85);
        if (Has(label, "تاریخ مراسم", "تاریخ عروسی", "تاریخ برگزاری", "تاریخ جشن", "تاریخ عقد")) return ("session.main.date", 0.9);
        if (Has(label, "مکان", "محل مراسم", "لوکیشن", "محل برگزاری")) return ("session.main.location", 0.85);

        var labelPerson = PersonOf(label);
        var person = labelPerson ?? PersonOf(ContractFieldCatalog.Norm(textBefore).Replace('_', ' '));
        var fromLabel = labelPerson != null;

        var studio = Has(label, "آتلیه", "مجری", "مجموعه", "شرکت", "موسسه", "مؤسسه");
        if (studio && Has(label, "نشانی", "آدرس")) return ("studio.address", 0.85);
        if (studio && Has(label, "تلفن", "تماس")) return ("studio.phone", 0.85);
        if (studio) return ("studio.name", 0.85);

        if (Has(label, "مشتری") && !Has(label, "همراه", "تلفن")) return ("customer.title", 0.8);

        string attr;
        if (Has(label, "سن") && person == "child") attr = "age";
        else if (Has(label, "تولد", "متولد")) attr = "birthDate";
        else if (Has(label, "همراه", "موبایل")) attr = "mobile";
        else if (Has(label, "تلفن", "تماس")) attr = "phone";
        else if (Has(label, "نشانی", "آدرس", "ساکن")) attr = "address";
        else if (Has(label, "نام") || fromLabel) attr = "fullName";
        else if (Has(label, "تاریخ")) return ("session.main.date", 0.5);
        else return (null, 0);

        if (person == null)
        {
            // Without a person word the address/phone usually belongs to the studio signing the contract.
            if (attr == "address") return ("studio.address", 0.5);
            if (attr == "phone") return ("studio.phone", 0.5);
            return (null, 0);
        }
        if (person == "child")
            return attr switch
            {
                "fullName" => ("child.fullName", fromLabel ? 0.9 : 0.75),
                "birthDate" => ("child.birthDate", fromLabel ? 0.9 : 0.75),
                "age" => ("child.age", 0.85),
                _ => (null, 0)
            };
        return ($"{person}.{attr}", fromLabel ? 0.9 : 0.75);
    }
}
