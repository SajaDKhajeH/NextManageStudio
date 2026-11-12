namespace Studio.Shared.Extentions;

public static class PhoneExtentions
{
    public static bool IsValidMobile(this string mobile)
    {
        if (string.IsNullOrEmpty(mobile))
            return false;
        if (mobile.StartsWith("09") && mobile.Length == 11)
            return true;
        return false;
    }

    /// <summary>
    /// Canonical Iranian mobile form <c>09xxxxxxxxx</c> for the accepted input forms <c>09…</c>, <c>9…</c>, <c>+989…</c>
    /// and <c>00989…</c> (surrounding whitespace ignored); <c>null</c> when the input is not a mobile number.
    /// Use it before lookups and throttling so different spellings of one number are one number (SEC-A05).
    /// </summary>
    public static string NormalizeMobile(this string mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return null;

        var m = mobile.Trim();
        if (m.StartsWith("+98"))
            m = "0" + m[3..];
        else if (m.StartsWith("0098"))
            m = "0" + m[4..];
        else if (m.StartsWith('9') && m.Length == 10)
            m = "0" + m;

        return m.Length == 11 && m.StartsWith("09") && m.All(char.IsAsciiDigit) ? m : null;
    }
}
