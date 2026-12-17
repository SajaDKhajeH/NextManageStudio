using System.Globalization;
using System.Text;

namespace Studio.Application.Features.Contracts;

/// <summary>Download name of a filled contract: «قرارداد_{number or project code}_{customer}_{date}.docx», safe for Windows.</summary>
public static class ContractFileName
{
    private const int MaxNumber = 30;
    private const int MaxCustomer = 60;

    public static string Build(string contractNumber, string projectCode, string customerTitle, string jalaliDate)
    {
        var number = Clean(contractNumber, MaxNumber);
        if (number.Length == 0) number = Clean(projectCode, MaxNumber);
        // The fixed first word rules out an empty name and Windows device names such as CON.
        var parts = new[] { "قرارداد", number, Clean(customerTitle, MaxCustomer), Clean(jalaliDate?.Replace('/', '-'), 10) };
        return string.Join("_", parts.Where(p => p.Length > 0)) + ".docx";
    }

    private static string Clean(string value, int max)
    {
        var result = new StringBuilder();
        var gap = false;
        foreach (var c in value ?? "")
        {
            // Zero-width non-joiner is part of Persian spelling; other format characters (bidi overrides) are dropped.
            if (c != '‌' && char.GetUnicodeCategory(c) == UnicodeCategory.Format) continue;
            if (char.IsWhiteSpace(c) || char.IsControl(c) || "\\/:*?\"<>|".Contains(c))
            {
                gap = result.Length > 0;
                continue;
            }
            if (gap) result.Append('_');
            gap = false;
            result.Append(c);
            if (result.Length >= max) break;
        }
        if (result.Length > 0 && char.IsHighSurrogate(result[^1])) result.Length--;
        return result.ToString().Trim('.', '_', '‌');
    }
}
