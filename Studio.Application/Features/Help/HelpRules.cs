using System.Text.RegularExpressions;

namespace Studio.Application.Features.Help;

internal static class HelpRules
{
    /// <summary>Serializes draft/publish/import so version numbers and the single-draft rule hold.</summary>
    public const string Lock = "help-pages";

    public static readonly Regex PageKeyPattern = new(@"^[a-z0-9][a-z0-9_\-]{0,79}$", RegexOptions.Compiled);
    public static readonly Regex TargetPattern = new(@"^[A-Za-z0-9_.\-]{0,80}$", RegexOptions.Compiled);
    public const string PageKeyMessage = "کلید صفحه فقط حروف انگلیسی کوچک، عدد، خط تیره و زیرخط (حداکثر ۸۰ نویسه) است";

    private const int MaxItems = 60;

    /// <summary>Validates structure and sanitizes every HTML field. Returns the clean content or an error message.</summary>
    public static (HelpContent Content, string Error) Normalize(HelpContent c)
    {
        if (c == null)
            return (null, "محتوای آموزش خالی است");
        c.Prerequisites ??= []; c.Sections ??= []; c.Steps ??= []; c.Examples ??= []; c.Faq ??= []; c.Errors ??= []; c.NextSteps ??= [];
        if (c.Prerequisites.Count > MaxItems || c.Sections.Count > MaxItems || c.Steps.Count > MaxItems || c.Examples.Count > MaxItems
            || c.Faq.Count > MaxItems || c.Errors.Count > 200 || c.NextSteps.Count > MaxItems)
            return (null, "تعداد موارد یکی از بخش‌ها از حد مجاز بیشتر است");

        c.Summary = Plain(c.Summary, 1000);
        foreach (var p in c.Prerequisites)
        {
            p.Text = Plain(p.Text, 500); p.LinkPage = Plain(p.LinkPage, 80); p.LinkSection = Plain(p.LinkSection, 80);
            if (!LinkOk(p.LinkPage)) return (null, "پیوند پیش‌نیاز معتبر نیست");
        }
        foreach (var p in c.NextSteps)
        {
            p.Text = Plain(p.Text, 500); p.LinkPage = Plain(p.LinkPage, 80); p.LinkSection = Plain(p.LinkSection, 80);
            if (!LinkOk(p.LinkPage)) return (null, "پیوند «گام بعدی» معتبر نیست");
        }
        foreach (var s in c.Sections)
        {
            s.Key = Plain(s.Key, 60); s.Title = Plain(s.Title, 200); s.Html = HelpSanitizer.Sanitize(s.Html);
            if (!string.IsNullOrEmpty(s.Key) && !TargetPattern.IsMatch(s.Key)) return (null, "کلید بخش معتبر نیست");
        }
        foreach (var s in c.Steps)
        {
            s.Target = Plain(s.Target, 80); s.Title = Plain(s.Title, 200); s.Html = HelpSanitizer.Sanitize(s.Html);
            if (!TargetPattern.IsMatch(s.Target ?? "")) return (null, "هدف مرحله معتبر نیست");
            if (!string.IsNullOrEmpty(s.ImageKey) && !Guid.TryParse(s.ImageKey, out _)) return (null, "شناسه تصویر معتبر نیست");
            s.Callouts ??= [];
            if (s.Callouts.Count > 30) return (null, "تعداد شماره‌های روی تصویر از حد مجاز بیشتر است");
            foreach (var k in s.Callouts)
            {
                k.Text = Plain(k.Text, 300);
                if (k.N is < 1 or > 99 || k.X is < 0 or > 100 || k.Y is < 0 or > 100) return (null, "موقعیت شماره روی تصویر معتبر نیست");
            }
        }
        foreach (var e in c.Examples)
        {
            e.Title = Plain(e.Title, 200); e.Html = HelpSanitizer.Sanitize(e.Html); e.Result = Plain(e.Result, 1000);
            e.Values ??= [];
            if (e.Values.Count > 60) return (null, "تعداد مقادیر مثال از حد مجاز بیشتر است");
            foreach (var v in e.Values) { v.Field = Plain(v.Field, 200); v.Value = Plain(v.Value, 500); }
        }
        foreach (var f in c.Faq) { f.Question = Plain(f.Question, 500); f.Html = HelpSanitizer.Sanitize(f.Html); }
        foreach (var e in c.Errors) { e.Message = Plain(e.Message, 500); e.Meaning = Plain(e.Meaning, 1000); e.Fix = Plain(e.Fix, 1000); }

        if (HelpContentSerializer.Serialize(c).Length > Studio.Domain.Entities.Help.HelpPageVersion.ContentMaxLength)
            return (null, "حجم محتوا از حد مجاز بیشتر است");
        return (c, null);
    }

    private static bool LinkOk(string key) => string.IsNullOrEmpty(key) || PageKeyPattern.IsMatch(key);

    /// <summary>Plain-text field: markup is not allowed (the client renders it with textContent), so tags are removed.</summary>
    private static string Plain(string value, int max)
    {
        if (string.IsNullOrWhiteSpace(value))
            return value == null ? null : "";
        var t = Regex.Replace(value, "<[^>]*>", "").Trim();
        return t.Length > max ? t[..max] : t;
    }
}