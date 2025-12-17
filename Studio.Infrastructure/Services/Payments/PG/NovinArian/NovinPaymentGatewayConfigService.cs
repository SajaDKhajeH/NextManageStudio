using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Models;
using Studio.Shared.Constants;

namespace Studio.Infrastructure.Services.Payments.PG.NovinArian;

public class NovinPaymentGatewayConfigService : IPaymentGatewayConfigService
{
    private readonly IStudioUnitOfWork _uow;

    public NovinPaymentGatewayConfigService(IStudioUnitOfWork uow)
    {
        _uow = uow;
    }

    public async Task<NovinTenantConfig> GetNovinConfigAsync(int tenantId, CancellationToken ct)
    {
        var corpPin = await _uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.Novin_CorporationPin)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        var terminalId = await _uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.Novin_TerminalId)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        if (string.IsNullOrWhiteSpace(corpPin) || string.IsNullOrWhiteSpace(terminalId))
            throw new Exception("تنظیمات درگاه نوین برای این تننت یافت نشد");

        return new NovinTenantConfig
        {
            CorporationPin = corpPin,
            TerminalId = terminalId
        };
    }

    public async Task<string> GetZarinpalMerchantIdAsync(int tenantId, CancellationToken ct)
    {
        var merchentCode = await _uow.Settings
            .Where(x => x.TenantId == tenantId && x.Key == SettingKeys.MerchentCode)
            .Select(x => x.Value)
            .SingleOrDefaultAsync(ct);

        if (string.IsNullOrWhiteSpace(merchentCode) )
            throw new Exception("تنظیمات درگاه زرین پال برای این تننت یافت نشد");

        return merchentCode;
    }
}