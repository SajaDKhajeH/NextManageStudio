using System.Text.Json;
using System.Text.RegularExpressions;
using Studio.Domain.Entities.Help;

namespace Studio.Application.Features.Help.Faq;

public sealed record FaqLink(string Text, string Url);

public static partial class FaqRules
{
    /// <summary>Serializes edits, so the order numbers and the "category is empty" check hold.</summary>
    public const string Lock = "help-faq";

    public const int MaxLinks = 4;
    public const int LinkTextMaxLength = 80;
    public const int LinkUrlMaxLength = 300;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    /// <summary>A page of the panel root with an optional query and fragment: no host, folder or script.</summary>
    [GeneratedRegex(@"^[A-Za-z][A-Za-z0-9_\-]{0,79}\.aspx(\?[A-Za-z0-9_\-=&%.]*)?(#[A-Za-z0-9_\-]*)?$")]
    private static partial Regex PageUrl();

    public static bool IsPageUrl(string url) => url is { Length: <= LinkUrlMaxLength } && PageUrl().IsMatch(url);

    public static string LinksJson(IEnumerable<FaqLink> links)
    {
        var list = (links ?? []).ToList();
        return list.Count == 0 ? null : JsonSerializer.Serialize(list, Json);
    }

    /// <summary>Unreadable or unsafe rows are dropped, so a bad edit in the database cannot reach a page.</summary>
    public static List<FaqLink> Links(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return [];
        try
        {
            return (JsonSerializer.Deserialize<List<FaqLink>>(json, Json) ?? []).Where(x => x != null && IsPageUrl(x.Url)).ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }

    /// <summary>What a search looks at, in this order; the answer counts least.</summary>
    public static IReadOnlyList<SearchField> SearchFields(string question, string keywords, string answer)
        => [new(question, 1), new(keywords, 0.95), new(answer, 0.45)];
}
