namespace Studio.Shared.Extentions;

public static class PhoneExtentions
{
    /// <summary>Is <paramref name="mobile"/> a mobile number in canonical form <c>09</c> + 9 ASCII digits (APP-205)?</summary>
    public static bool IsValidMobile(this string mobile)
        => mobile is { Length: 11 } && mobile.StartsWith("09") && mobile.All(char.IsAsciiDigit);

    /// <summary>
    /// Canonical Iranian mobile form <c>09xxxxxxxxx</c> for the accepted input forms <c>09…</c>, <c>9…</c>, <c>+989…</c>
    /// and <c>00989…</c> (spaces/dashes ignored, Persian and Arabic-Indic digits accepted — APP-205); <c>null</c> when the input is not a mobile number.
    /// Use it before lookups and throttling so different spellings of one number are one number (SEC-A05).
    /// </summary>
    public static string? NormalizeMobile(this string mobile)
    {
        if (string.IsNullOrWhiteSpace(mobile))
            return null;

        var m = new string(mobile.Trim().Select(ToAsciiDigit).Where(c => c != ' ' && c != '-').ToArray());
        if (m.StartsWith("+98"))
            m = "0" + m[3..];
        else if (m.StartsWith("0098"))
            m = "0" + m[4..];
        else if (m.StartsWith('9') && m.Length == 10)
            m = "0" + m;

        return m.Length == 11 && m.StartsWith("09") && m.All(char.IsAsciiDigit) ? m : null;
    }

    private static char ToAsciiDigit(char c) => c switch
    {
        >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
        >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
        _ => c
    };
}
