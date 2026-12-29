using System.Text.Json;
using System.Text.RegularExpressions;
using Studio.Domain.Entities.Support;
using Studio.Domain.Enums;

namespace Studio.Application.Features.SupportTickets;

/// <summary>Pure checks on what a browser sends with a report: nothing in it is trusted.</summary>
public static partial class SupportTicketRules
{
    public const int MaxFiles = 3;
    public const int MaxFileBytes = 2 * 1024 * 1024;
    public const int MaxContextItems = 10;
    public const int MaxContextInputLength = 40_000;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [GeneratedRegex(@"eyJ[A-Za-z0-9_-]+\.[A-Za-z0-9_-]+\.[A-Za-z0-9_-]*")]
    private static partial Regex Jwt();

    [GeneratedRegex(@"[0-9a-fA-F]{8}-?[0-9a-fA-F]{4}-?[0-9a-fA-F]{4}-?[0-9a-fA-F]{4}-?[0-9a-fA-F]{12}")]
    private static partial Regex Identifier();

    /// <summary>Mobile numbers, national codes, card numbers — Latin or Persian digits.</summary>
    [GeneratedRegex(@"\d{8,}")]
    private static partial Regex LongNumber();

    public static string Redact(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var clean = Jwt().Replace(value, "[token]");
        clean = Identifier().Replace(clean, "[id]");
        clean = LongNumber().Replace(clean, "[number]").Trim();
        return Limit(clean, maxLength);
    }

    /// <summary>Path only: no host, query string or fragment (they carry ids and codes).</summary>
    public static string CleanPath(string url)
    {
        if (string.IsNullOrWhiteSpace(url))
            return null;
        var path = url.Trim();
        var cut = path.IndexOfAny(['?', '#']);
        if (cut >= 0)
            path = path[..cut];
        if (path.Contains("://") && Uri.TryCreate(path, UriKind.Absolute, out var absolute))
            path = absolute.AbsolutePath;
        return Redact(path, SupportTicket.PageUrlMaxLength);
    }

    public static string Limit(string value, int maxLength)
        => value == null || value.Length <= maxLength ? value : value[..maxLength];

    private sealed record ApiError(string At, string Method, string Route, int? Status, string TraceId, string Message);

    private sealed record ScriptError(string At, string Message, string Source, int? Line);

    private sealed record ClientContext(List<ApiError> ApiErrors, List<ScriptError> JsErrors);

    /// <summary>Rebuilds the context from the known fields only; anything unreadable is dropped.</summary>
    public static string SanitizeContext(string json)
    {
        if (string.IsNullOrWhiteSpace(json) || json.Length > MaxContextInputLength)
            return null;
        ClientContext context;
        try
        {
            context = JsonSerializer.Deserialize<ClientContext>(json, Json);
        }
        catch (JsonException)
        {
            return null;
        }
        if (context == null)
            return null;

        var api = (context.ApiErrors ?? []).Where(x => x != null).TakeLast(MaxContextItems)
            .Select(x => new ApiError(Limit(x.At, 30), Limit(x.Method, 10), CleanPath(x.Route), x.Status,
                TraceId(x.TraceId), Redact(x.Message, 300)))
            .ToList();
        var scripts = (context.JsErrors ?? []).Where(x => x != null).TakeLast(MaxContextItems)
            .Select(x => new ScriptError(Limit(x.At, 30), Redact(x.Message, 300), CleanPath(x.Source), x.Line))
            .ToList();
        return api.Count == 0 && scripts.Count == 0 ? null : JsonSerializer.Serialize(new ClientContext(api, scripts), Json);
    }

    /// <summary>A trace id is matched against the server log, so it is kept as it is when it looks like one.</summary>
    private static string TraceId(string value)
        => value is { Length: > 0 and <= 80 } && value.All(c => char.IsAsciiLetterOrDigit(c) || c is ':' or '-') ? value : null;

    /// <summary>The image type read from the file's first bytes; null for anything else (the file name is ignored).</summary>
    public static string ImageContentType(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length >= 8 && bytes[..8].SequenceEqual((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return "image/png";
        if (bytes.Length >= 3 && bytes[0] == 0xFF && bytes[1] == 0xD8 && bytes[2] == 0xFF)
            return "image/jpeg";
        if (bytes.Length >= 12 && bytes[..4].SequenceEqual("RIFF"u8) && bytes.Slice(8, 4).SequenceEqual("WEBP"u8))
            return "image/webp";
        return null;
    }

    public static string Code(long id, SupportTicketKind kind) => (kind == SupportTicketKind.Question ? "Q-" : "ER-") + id;

    public static bool IsClosed(SupportTicketStatus status)
        => status is SupportTicketStatus.Closed or SupportTicketStatus.Rejected or SupportTicketStatus.Duplicate;

    public static bool NeedsNote(SupportTicketStatus status)
        => status is SupportTicketStatus.Rejected or SupportTicketStatus.Duplicate;

    public static string SeverityTitle(SupportSeverity severity) => severity switch
    {
        SupportSeverity.Blocking => "کار متوقف شده",
        SupportSeverity.Workaround => "راه دیگری دارد",
        _ => "ظاهری"
    };

    /// <summary>The notice deliberately carries no description, name or picture.</summary>
    public static string NoticeText(string environment, long ticketId, string tenantName, SupportSeverity severity, string page,
        SupportTicketKind kind = SupportTicketKind.Report)
        => kind == SupportTicketKind.Question
            ? $"سوال جدید کاربر ({environment})\nکد: {Code(ticketId, kind)}\nآتلیه: {tenantName}\nصفحه: {page ?? "-"}"
            : $"گزارش خطای جدید ({environment})\nکد: ER-{ticketId}\nآتلیه: {tenantName}\nشدت: {SeverityTitle(severity)}\nصفحه: {page ?? "-"}";
}
