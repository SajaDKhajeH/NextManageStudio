using Studio.Application.Common.Models;

namespace Studio.Application.Common.Interfaces;

public interface IPaymentGatewayConfigService
{
    /// <summary>
    /// دریافت تنظیمات درگاه نوین برای یک تننت
    /// </summary>
    Task<NovinTenantConfig> GetNovinConfigAsync(int tenantId, CancellationToken ct);
    Task<string> GetZarinpalMerchantIdAsync(int tenantId, CancellationToken ct);
}