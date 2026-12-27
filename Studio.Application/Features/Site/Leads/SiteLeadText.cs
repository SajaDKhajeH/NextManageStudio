using System.Text;
using Studio.Application.Features.Alerts;
using Studio.Domain.Entities;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Site.Leads;

/// <summary>
/// Turns what a visitor typed on the website into the texts staff see. The visitor is anonymous: nothing here is trusted, and
/// too long a text is cut instead of refused, so that no request is lost over it.
/// </summary>
public static class SiteLeadText
{
    public const string Marker = "[درخواست از وب‌سایت - شماره تأیید نشده]";
    public const int NamePartMaxLength = 59;
    public const int DescriptionMaxLength = 4000;
    private const int ShortMaxLength = 200;
    private const int MessageMaxLength = 3000;

    /// <summary>First word → first name, the rest → last name; «-» when there is only one word, as in the staff registration.</summary>
    public static (string FirstName, string LastName) SplitName(string fullName)
    {
        var words = Line(fullName, 2 * NamePartMaxLength).Split(' ', 2);
        return (Cut(words[0], NamePartMaxLength), words.Length > 1 ? Cut(words[1], NamePartMaxLength) : "-");
    }

    public static string Describe(ReceiveSiteLeadCommand lead, string mobile)
    {
        var text = new StringBuilder(Marker);
        Add("نوع درخواست", lead.Kind switch
        {
            "Samples" => "دیدن نمونه فیلم",
            "Consultation" => "مشاوره و قیمت",
            _ => Line(lead.Kind, ShortMaxLength)
        });
        Add("راه ارتباط", lead.Source switch
        {
            "Site" => "وب‌سایت",
            "Phone" => "تلفنی",
            "InPerson" => "حضوری",
            "SocialNetwork" => "شبکه اجتماعی",
            _ => Line(lead.Source, ShortMaxLength)
        });
        Add("نام", Line(lead.FullName, ShortMaxLength));
        Add("موبایل", mobile);
        Add("خدمت", Line(lead.Service, ShortMaxLength));
        Add("تاریخ مراسم", Line(lead.EventDate, ShortMaxLength));
        Add("شهر", Line(lead.City, ShortMaxLength));
        Add("کد پیگیری سایت", Line(lead.ReferenceCode, SiteLead.ReferenceCodeMaxLength));
        // A date outside this range is a mistake of the sender, and the Persian calendar cannot show every one.
        if (lead.CreatedAt is { Year: > 2000 and < 2100 } created)
        {
            var local = AlertTime.ToTehran(created.UtcDateTime);
            Add("زمان ثبت در سایت", $"{local.ToShamsi()} - {local:HH:mm}");
        }
        Add("پیام", Cut(Clean(lead.Message, keepLines: true), MessageMaxLength));
        return Cut(text.ToString(), DescriptionMaxLength);

        void Add(string label, string value)
        {
            if (value.Length > 0)
                text.Append('\n').Append(label).Append(": ").Append(value);
        }
    }

    /// <summary>One line of plain text.</summary>
    public static string Line(string value, int maxLength) => Cut(Clean(value, keepLines: false), maxLength);

    /// <summary>
    /// Without control and direction-override characters, and with ‹ › for angle brackets: the panel must escape what it shows,
    /// but text of an anonymous visitor must not become markup in a page that forgets to.
    /// </summary>
    private static string Clean(string value, bool keepLines)
    {
        if (string.IsNullOrWhiteSpace(value))
            return "";
        var text = new StringBuilder(value.Length);
        foreach (var c in value.ReplaceLineEndings("\n"))
        {
            var clean = c switch
            {
                '\n' when keepLines => '\n',
                '<' => '‹',
                '>' => '›',
                >= '\u202A' and <= '\u202E' or >= '\u2066' and <= '\u2069' => '\0',
                _ when char.IsWhiteSpace(c) || char.IsControl(c) => ' ',
                _ => c
            };
            if (clean == '\0' || (clean == ' ' && (text.Length == 0 || char.IsWhiteSpace(text[^1]))))
                continue;
            text.Append(clean);
        }
        return text.ToString().Trim();
    }

    private static string Cut(string value, int maxLength)
    {
        if (value.Length <= maxLength)
            return value;
        var end = char.IsHighSurrogate(value[maxLength - 2]) ? maxLength - 2 : maxLength - 1;
        return value[..end] + "…";
    }
}
