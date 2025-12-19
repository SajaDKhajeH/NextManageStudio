namespace Studio.Application.Common.Interfaces.Config;

public interface IPaymentGatewayConfigService
{
    Task<string> GetNovinConfigAsync(int tenantId, CancellationToken ct);
    Task<string> GetZarinpalMerchantIdAsync(int tenantId, CancellationToken ct);
}