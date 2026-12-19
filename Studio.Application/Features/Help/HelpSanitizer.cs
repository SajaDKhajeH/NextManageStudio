using System.Text;
using System.Text.RegularExpressions;

namespace Studio.Application.Features.Help;

/// <summary>
/// Allow-list HTML sanitizer for tutorial text. Any tag that is not listed is dropped (its text is kept; script/style content is
/// dropped); allowed tags are rebuilt without attributes except a checked <c>href</c> on links and <c>data-help-img</c> (a guid) on images.
/// There is no package for this in the solution, so it is a small tokenizer, deliberately strict.
/// </summary>
public static class HelpSanitizer
{
    private static readonly HashSet<string> Allowed = new(StringComparer.Ordinal)
    {
        "p", "br", "strong", "b", "em", "i", "u", "ul", "ol", "li", "h3", "h4", "blockquote", "code", "hr", "a", "img"
    };
    private static readonly HashSet<string> VoidTags = new(StringComparer.Ordinal) { "br", "hr", "img" };
    private static readonly HashSet<string> DropContent = new(StringComparer.Ordinal) { "script", "style", "iframe", "object", "embed", "template" };

    private static readonly Regex Entity = new(@"^&(#\d{1,6}|#x[0-9a-fA-F]{1,5}|[a-zA-Z]{2,10});", RegexOptions.Compiled);
    private static readonly Regex TagName = new(@"^<(/?)([a-zA-Z][a-zA-Z0-9]*)", RegexOptions.Compiled);
    private static readonly Regex HrefAttr = new("""\shref\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex ImgAttr = new("""\sdata-help-img\s*=\s*(?:"([^"]*)"|'([^']*)')""", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SafeHref = new(@"^(https?://[^\s<>""']+|/[^\s<>""']*|#show-[A-Za-z0-9_.\-]{1,80}|Guide/[A-Za-z0-9_\-]+\.html|[A-Za-z0-9_\-./]+\.aspx(\?[A-Za-z0-9_\-=&%.]*)?(#[A-Za-z0-9_\-]*)?)$", RegexOptions.Compiled);

    public static string Sanitize(string html)
    {
        if (string.IsNullOrEmpty(html))
            return html;

        var sb = new StringBuilder(html.Length);
        var i = 0;
        while (i < html.Length)
        {
            var c = html[i];
            if (c == '<')
            {
                var end = html.IndexOf('>', i);
                var m = TagName.Match(html.Substring(i, Math.Min(60, html.Length - i)));
                if (end < 0 || !m.Success)
                {
                    sb.Append("&lt;");
                    i++;
                    continue;
                }
                var tag = html.Substring(i, end - i + 1);
                var closing = m.Groups[1].Value == "/";
                var name = m.Groups[2].Value.ToLowerInvariant();
                i = end + 1;

                if (DropContent.Contains(name) && !closing)
                {
                    var close = html.IndexOf("</" + name, i, StringComparison.OrdinalIgnoreCase);
                    if (close < 0) { i = html.Length; }
                    else
                    {
                        var closeEnd = html.IndexOf('>', close);
                        i = closeEnd < 0 ? html.Length : closeEnd + 1;
                    }
                    continue;
                }
                if (!Allowed.Contains(name))
                    continue;
                if (closing)
                {
                    if (!VoidTags.Contains(name))
                        sb.Append("</").Append(name).Append('>');
                    continue;
                }
                switch (name)
                {
                    case "a":
                        var href = Attr(HrefAttr, tag);
                        if (href != null && SafeHref.IsMatch(href))
                            sb.Append("<a href=\"").Append(href.Replace("&", "&amp;")).Append(href.StartsWith('#') ? "\">" : "\" rel=\"noopener\">");
                        else
                            sb.Append("<a>");
                        break;
                    case "img":
                        var key = Attr(ImgAttr, tag);
                        if (key != null && Guid.TryParse(key, out var g))
                            sb.Append("<img data-help-img=\"").Append(g.ToString("D")).Append("\" alt=\"\">");
                        break;
                    default:
                        sb.Append('<').Append(name).Append('>');
                        break;
                }
                continue;
            }
            if (c == '>')
            {
                sb.Append("&gt;");
                i++;
                continue;
            }
            if (c == '&')
            {
                var rest = html.Substring(i, Math.Min(12, html.Length - i));
                var e = Entity.Match(rest);
                if (e.Success) { sb.Append(e.Value); i += e.Length; }
                else { sb.Append("&amp;"); i++; }
                continue;
            }
            sb.Append(c);
            i++;
        }
        return sb.ToString();
    }

    /// <summary>Tag-less text, used for search snippets.</summary>
    public static string ToPlainText(string html)
        => string.IsNullOrEmpty(html) ? "" : Regex.Replace(System.Net.WebUtility.HtmlDecode(Regex.Replace(html, "<[^>]*>", " ")), @"\s+", " ").Trim();

    private static string Attr(Regex re, string tag)
    {
        var m = re.Match(tag);
        if (!m.Success)
            return null;
        return System.Net.WebUtility.HtmlDecode(m.Groups[1].Success ? m.Groups[1].Value : m.Groups[2].Value).Trim();
    }
}