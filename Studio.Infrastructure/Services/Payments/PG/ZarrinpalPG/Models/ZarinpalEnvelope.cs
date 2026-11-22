using System.Text.Json;

namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

/// <summary>
/// Zarinpal v4 response envelope (INFRA-03): <c>{"data": {...}, "errors": []}</c> on success and
/// <c>{"data": [], "errors": {"code": -9, "message": "..."}}</c> on failure — each member is an object OR an empty
/// array, which a typed model cannot bind (it threw <see cref="JsonException"/> → "خطای سیستمی").
/// </summary>
public sealed class ZarinpalEnvelope
{
    private ZarinpalEnvelope() { ErrorMessage = ""; }

    /// <summary>The <c>data</c> object, or null when the call failed.</summary>
    public JsonElement? Data { get; private init; }
    public int? ErrorCode { get; private init; }
    public string ErrorMessage { get; private init; }

    public bool HasData => Data.HasValue;

    public static ZarinpalEnvelope Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new ZarinpalEnvelope { ErrorMessage = "پاسخ خالی از زرین‌پال" };

        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            JsonElement? data = null;
            int? errorCode = null;
            string? errorMessage = null;

            if (root.TryGetProperty("data", out var d) && d.ValueKind == JsonValueKind.Object)
                data = d.Clone();

            if (root.TryGetProperty("errors", out var e) && e.ValueKind == JsonValueKind.Object)
            {
                if (e.TryGetProperty("code", out var c) && c.ValueKind == JsonValueKind.Number)
                    errorCode = c.GetInt32();
                if (e.TryGetProperty("message", out var m) && m.ValueKind == JsonValueKind.String)
                    errorMessage = m.GetString();
            }

            return new ZarinpalEnvelope { Data = data, ErrorCode = errorCode, ErrorMessage = errorMessage ?? "" };
        }
        catch (JsonException)
        {
            return new ZarinpalEnvelope { ErrorMessage = "پاسخ نامعتبر از زرین‌پال" };
        }
    }

    public int? DataInt(string name)
        => DataLong(name) is { } l && l >= int.MinValue && l <= int.MaxValue ? (int)l : null;

    public long? DataLong(string name)
        => Data is { } d && d.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetInt64() : null;

    public string? DataString(string name)
        => Data is { } d && d.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    /// <summary>The failure text for the user: Zarinpal's message (with its code) or a fallback.</summary>
    public string FailureMessage(string fallback)
        => ErrorMessage is { Length: > 0 } msg ? (ErrorCode is { } code ? $"{msg} ({code})" : msg) : fallback;
}
