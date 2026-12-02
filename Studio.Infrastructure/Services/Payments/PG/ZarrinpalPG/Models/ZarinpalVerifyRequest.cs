using System.Text.Json.Serialization;

namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;

/// <summary>Zarinpal v4 verify body (INFRA-03: snake_case names).</summary>
public class ZarinpalVerifyRequest
{
    [JsonPropertyName("merchant_id")] public string? MerchantId { get; set; }
    [JsonPropertyName("amount")] public long Amount { get; set; }
    [JsonPropertyName("authority")] public string? Authority { get; set; }
}
