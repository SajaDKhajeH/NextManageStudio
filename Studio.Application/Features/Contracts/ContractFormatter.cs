using System.Globalization;
using System.Text;

namespace Studio.Application.Features.Contracts;

/// <summary>قالب‌بندی مقدارها برای چاپ: رقم فارسی، مبلغ، به حروف، تاریخ بلند.</summary>
public static class ContractFormatter
{
    public static readonly string[] MonthNames =
        ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];
    public static readonly string[] WeekDays =
        ["یکشنبه", "دوشنبه", "سه‌شنبه", "چهارشنبه", "پنجشنبه", "جمعه", "شنبه"];

    /// <summary>قالب‌های ممکن در برچسب Word ↔ مقدار API.</summary>
    public static readonly (string Api, string Tag)[] FormatTokens =
        [("words", "حروف"), ("toman", "تومان"), ("rial", "ریال"), ("long", "بلند"), ("weekday", "روز_هفته")];

    public static string ApiFormatOfToken(string token)
    {
        if (string.IsNullOrWhiteSpace(token)) return null;
        var t = token.Trim().Replace(' ', '_');
        foreach (var f in FormatTokens)
            if (f.Tag == t || f.Api.Equals(t, StringComparison.OrdinalIgnoreCase)) return f.Api;
        return null;
    }

    public static string TokenOfApiFormat(string api)
        => FormatTokens.Where(f => f.Api == api).Select(f => f.Tag).FirstOrDefault();

    public static string ToPersianDigits(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var sb = new StringBuilder(s.Length);
        foreach (var c in s) sb.Append(c is >= '0' and <= '9' ? (char)('۰' + (c - '0')) : c);
        return sb.ToString();
    }

    public static string ToEnglishDigits(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var sb = new StringBuilder(s.Length);
        foreach (var c in s)
            sb.Append(c is >= '۰' and <= '۹' ? (char)('0' + (c - '۰')) : c is >= '٠' and <= '٩' ? (char)('0' + (c - '٠')) : c);
        return sb.ToString();
    }

    public static string Money(decimal value, string format, bool isToman)
    {
        var v = value;
        var unit = isToman ? "تومان" : "ریال";
        if (format == "rial" && isToman) { v *= 10; unit = "ریال"; }
        else if (format == "toman" && !isToman) { v /= 10; unit = "تومان"; }
        else if (format == "rial") unit = "ریال";
        else if (format == "toman") unit = "تومان";
        v = Math.Round(v, 0, MidpointRounding.AwayFromZero);
        if (format == "words") return NumberToWords((long)v) + " " + unit;
        var digits = ToPersianDigits(((long)v).ToString("N0", CultureInfo.InvariantCulture).Replace(",", "٬"));
        return format is "toman" or "rial" ? digits + " " + unit : digits;
    }

    public static string Number(decimal value, string format)
        => format == "words" ? NumberToWords((long)Math.Round(value)) : ToPersianDigits(value.ToString("0.##", CultureInfo.InvariantCulture));

    /// <summary>تاریخ شمسی <c>yyyy/MM/dd</c> → متن. format: "" | long | weekday.</summary>
    public static string Date(string jalali, string format)
    {
        if (!TryParseJalali(jalali, out var y, out var m, out var d)) return null;
        if (string.IsNullOrEmpty(format) || format is not ("long" or "weekday"))
            return ToPersianDigits($"{y:0000}/{m:00}/{d:00}");
        var text = $"{ToPersianDigits(d.ToString())} {MonthNames[m - 1]} {ToPersianDigits(y.ToString())}";
        if (format == "weekday")
        {
            try
            {
                var g = new PersianCalendar().ToDateTime(y, m, d, 0, 0, 0, 0);
                text = WeekDays[(int)g.DayOfWeek] + " " + text;
            }
            catch (ArgumentOutOfRangeException) { /* invalid day: keep the long date without weekday */ }
        }
        return text;
    }

    public static bool TryParseJalali(string s, out int y, out int m, out int d)
    {
        y = m = d = 0;
        if (string.IsNullOrWhiteSpace(s)) return false;
        var p = ToEnglishDigits(s.Trim()).Split('/');
        return p.Length == 3 && int.TryParse(p[0], out y) && int.TryParse(p[1], out m) && int.TryParse(p[2], out d)
               && m is >= 1 and <= 12 && d is >= 1 and <= 31;
    }

    public static string TodayJalali()
    {
        var pc = new PersianCalendar();
        var now = TimeZoneInfo.ConvertTime(DateTime.UtcNow, TimeZoneInfo.FindSystemTimeZoneById(
            OperatingSystem.IsWindows() ? "Iran Standard Time" : "Asia/Tehran"));
        return $"{pc.GetYear(now):0000}/{pc.GetMonth(now):00}/{pc.GetDayOfMonth(now):00}";
    }

    private static readonly string[] Ones = ["", "یک", "دو", "سه", "چهار", "پنج", "شش", "هفت", "هشت", "نه", "ده", "یازده", "دوازده",
        "سیزده", "چهارده", "پانزده", "شانزده", "هفده", "هجده", "نوزده"];
    private static readonly string[] Tens = ["", "", "بیست", "سی", "چهل", "پنجاه", "شصت", "هفتاد", "هشتاد", "نود"];
    private static readonly string[] Hundreds = ["", "یکصد", "دویست", "سیصد", "چهارصد", "پانصد", "ششصد", "هفتصد", "هشتصد", "نهصد"];
    private static readonly string[] Scales = ["", "هزار", "میلیون", "میلیارد", "بیلیون"];

    /// <summary>عدد صحیح به حروف فارسی (مثل «دوازده میلیون و پانصد هزار»).</summary>
    public static string NumberToWords(long n)
    {
        if (n == 0) return "صفر";
        if (n < 0) return "منفی " + NumberToWords(-n);
        var groups = new List<string>();
        var scale = 0;
        while (n > 0)
        {
            var part = (int)(n % 1000);
            n /= 1000;
            if (part > 0)
            {
                var w = Below1000(part);
                groups.Add(scale == 0 ? w : scale == 1 && part == 1 ? Scales[1] : w + " " + Scales[scale]);
            }
            scale++;
        }
        groups.Reverse();
        return string.Join(" و ", groups);
    }

    private static string Below1000(int n)
    {
        var parts = new List<string>();
        if (n >= 100) parts.Add(Hundreds[n / 100]);
        n %= 100;
        if (n >= 20)
        {
            parts.Add(Tens[n / 10]);
            if (n % 10 > 0) parts.Add(Ones[n % 10]);
        }
        else if (n > 0) parts.Add(Ones[n]);
        return string.Join(" و ", parts);
    }
}
