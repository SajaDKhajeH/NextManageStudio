using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces.Config;
using Studio.Infrastructure.Exceptions;
using Studio.Shared.Constants;

namespace Studio.Infrastructure.Services.Payments;

public class PaymentGatewayConfigService : IPaymentGatewayConfigService
{
    private readonly IStudioUnitOfWork _uow;

    public PaymentGatewayConfigService(IStudioUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<string> GetNovinConfigAsync(int tenantId, CancellationToken ct)
    {
        var corpPin = await _uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.Novin_CorporationPin)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        if (corpPin == null)
            throw new PaymentGatewayException("تنظیمات درگاه نوین یافت نشد");

        return corpPin;
    }

    public async Task<string> GetZarinpalMerchantIdAsync(int tenantId, CancellationToken ct)
    {
        var merchantId = await _uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.MerchentCode)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        if (merchantId == null)
            throw new PaymentGatewayException("مرچنت زرین‌پال یافت نشد");

        return merchantId;
    }
}