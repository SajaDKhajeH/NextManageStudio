namespace Studio.Application.Common.Interfaces;

public interface IPaymentGatewayConfigService
{
    Task<string> GetNovinConfigAsync(int tenantId, CancellationToken ct);
    Task<string> GetZarinpalMerchantIdAsync(int tenantId, CancellationToken ct);
}