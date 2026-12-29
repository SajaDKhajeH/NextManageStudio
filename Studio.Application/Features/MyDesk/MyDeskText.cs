using System.Text.RegularExpressions;

namespace Studio.Application.Features.MyDesk;

/// <summary>
/// Titles the office types itself (a family, a project type) sometimes carry a phone number or an amount. A photographer
/// or videographer never sees either, so every such title goes through here. Free text (notes, descriptions, the project's
/// own title) is not masked but never returned: a number can also be written in words.
/// </summary>
public static partial class MyDeskText
{
    /// <summary>Drops every run of four or more digits (Latin, Persian or Arabic), also when split by separators.</summary>
    public static string WithoutNumbers(string text)
        => string.IsNullOrEmpty(text) ? text : Spaces().Replace(LongNumber().Replace(text, " "), " ").Trim(' ', '-', '،', ',', '/', ':');

    [GeneratedRegex(@"\+?\d(?:[\s\-_.,/\\()+،٬٫\u200c\u200e\u200f]*\d){3,}")]
    private static partial Regex LongNumber();

    [GeneratedRegex(@"\(\s*\)|\s+")]
    private static partial Regex Spaces();
}
