using System.Text.Json;
using System.Text.Json.Serialization;

namespace Studio.Application.Features.Help;

/// <summary>The body of one tutorial version. Every <c>*Html</c> field is passed through <see cref="HelpSanitizer"/> before it is stored.</summary>
public class HelpContent
{
    public string Summary { get; set; }
    public List<HelpPrerequisite> Prerequisites { get; set; } = [];
    public List<HelpSection> Sections { get; set; } = [];
    public List<HelpTourStep> Steps { get; set; } = [];
    public List<HelpExample> Examples { get; set; } = [];
    public List<HelpFaq> Faq { get; set; } = [];
    public List<HelpErrorEntry> Errors { get; set; } = [];
    public List<HelpLink> NextSteps { get; set; } = [];
}

public class HelpPrerequisite
{
    public string Text { get; set; }
    /// <summary>Page key of the tutorial that explains how to satisfy it, optional.</summary>
    public string LinkPage { get; set; }
    public string LinkSection { get; set; }
}

public class HelpLink
{
    public string Text { get; set; }
    public string LinkPage { get; set; }
    public string LinkSection { get; set; }
}

public class HelpSection
{
    /// <summary>Anchor used by <c>?help=</c> deep links.</summary>
    public string Key { get; set; }
    public string Title { get; set; }
    public string Html { get; set; }
}

public class HelpCallout
{
    public int N { get; set; }
    /// <summary>Position in percent of the image width/height.</summary>
    public double X { get; set; }
    public double Y { get; set; }
    public string Text { get; set; }
}

public class HelpTourStep
{
    /// <summary>Value of the <c>data-help-target</c> attribute on the page; empty for a step that is only text.</summary>
    public string Target { get; set; }
    public string Title { get; set; }
    public string Html { get; set; }
    /// <summary>Key (guid) of an uploaded <c>HelpImage</c>.</summary>
    public string ImageKey { get; set; }
    public List<HelpCallout> Callouts { get; set; } = [];
}

public class HelpExample
{
    public string Title { get; set; }
    public string Html { get; set; }
    public List<HelpExampleValue> Values { get; set; } = [];
    public string Result { get; set; }
}

public class HelpExampleValue
{
    public string Field { get; set; }
    public string Value { get; set; }
}

public class HelpFaq
{
    public string Question { get; set; }
    public string Html { get; set; }
}

public class HelpErrorEntry
{
    public string Message { get; set; }
    public string Meaning { get; set; }
    public string Fix { get; set; }
}

public static class HelpContentSerializer
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public static string Serialize(HelpContent content) => JsonSerializer.Serialize(content, Options);

    public static HelpContent Deserialize(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new HelpContent();
        return JsonSerializer.Deserialize<HelpContent>(json, Options) ?? new HelpContent();
    }
}