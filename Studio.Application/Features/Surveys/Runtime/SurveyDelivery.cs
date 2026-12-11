using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Runtime;

/// <summary>Survey runtime options (section <c>Survey</c>). Both values are optional; a missing one makes dispatch fail closed, never crash start-up.</summary>
public sealed class SurveyOptions
{
    public const string SectionName = "Survey";

    /// <summary>Trusted public origin (https) the SMS link points to. Empty = the tenant's own domain.</summary>
    public string PublicBaseUrl { get; set; }

    /// <summary>Secret the recoverable token copy is encrypted with. Empty = derived by the API from the JWT signing key.</summary>
    public string TokenKey { get; set; }
}

public sealed record SurveyToken(string Value, string Hash, string Protected);

/// <summary>Opaque survey token: &gt;= 256 random bits; lookup by hash; an encrypted copy lets staff re-open the link and reminders reuse it.</summary>
public interface ISurveyTokenService
{
    bool IsAvailable { get; }
    SurveyToken Create();
    string Hash(string token);
    string Reveal(string protectedToken);
}

public static class SurveyContacts
{
    /// <summary>Iranian mobile in the local 09xxxxxxxxx form, or null when it is not one.</summary>
    public static string NormalizeMobile(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        var digits = new string(raw.Select(ToLatinDigit).Where(char.IsDigit).ToArray());
        if (digits.StartsWith("0098")) digits = digits[4..];
        else if (digits.StartsWith("98") && digits.Length == 12) digits = digits[2..];
        if (digits.Length == 10 && digits[0] == '9') digits = "0" + digits;
        return digits.Length == 11 && digits.StartsWith("09") ? digits : null;
    }

    public static string Mask(string mobile) => mobile is { Length: >= 4 } ? "…" + mobile[^4..] : null;

    private static char ToLatinDigit(char c) => c switch
    {
        >= '\u06F0' and <= '\u06F9' => (char)('0' + (c - '\u06F0')),
        >= '\u0660' and <= '\u0669' => (char)('0' + (c - '\u0660')),
        _ => c
    };

    public const string LinkPlaceholder = "{SurveyLink}";
    public static string Render(string template, string url) => template.Replace(LinkPlaceholder, url);
}
