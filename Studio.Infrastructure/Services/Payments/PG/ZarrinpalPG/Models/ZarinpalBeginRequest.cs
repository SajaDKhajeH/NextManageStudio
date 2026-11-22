using System.Text.Json.Serialization;

namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

/// <summary>Zarinpal v4 payment request body (INFRA-03: snake_case names; web defaults sent camelCase).</summary>
public class ZarinpalBeginRequest
{
    [JsonPropertyName("merchant_id")] public string? MerchantId { get; set; }
    [JsonPropertyName("amount")] public long Amount { get; set; }
    [JsonPropertyName("callback_url")] public string? CallbackUrl { get; set; }
    [JsonPropertyName("description")] public string? Description { get; set; }
    [JsonPropertyName("metadata")] public object? Metadata { get; set; }
}
