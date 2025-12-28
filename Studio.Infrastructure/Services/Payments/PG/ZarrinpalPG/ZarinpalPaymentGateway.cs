using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Config;
using Studio.Application.Common.Models.Payments;
using Studio.Infrastructure.Exceptions;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;
using Studio.Shared.PG;
using System.Net.Http.Json;

namespace Studio.Infrastructure.Services.Payments.PG.Zarinpal;

public class ZarinpalPaymentGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly ILogger<ZarinpalPaymentGateway> _logger;
    private readonly ZarinpalOptions _options;
    private readonly IPaymentGatewayConfigService _configService;
    private readonly ICurrentTenantService _tenantService;

    public ZarinpalPaymentGateway(
        HttpClient http,
        ILogger<ZarinpalPaymentGateway> logger,
        IOptions<ZarinpalOptions> options,
        IPaymentGatewayConfigService configService,
        ICurrentTenantService tenantService)
    {
        _http = http;
        _logger = logger;
        _options = options.Value;
        _configService = configService;
        _tenantService = tenantService;
    }

    public async Task<Result<PGResponseData>> BeginAsync(PGBeginRequest request, CancellationToken ct)
    {
        try
        {
            int tenantId = _tenantService.CurrentTenant.TenantId;

            // MerchantId از DB خوانده می‌شود
            var merchantId = await _configService.GetZarinpalMerchantIdAsync(tenantId, ct);

            var payload = new ZarinpalBeginRequest
            {
                MerchantId = merchantId,
                Amount = request.Amount,
                CallbackUrl = request.CallbackUrl,
                Description = request.Description,
                Metadata = new { mobile = request.PayerMobile }
            };

            var url = $"{_options.ApiBaseUrl}/pg/v4/payment/request.json";

            var response = await _http.PostAsJsonAsync(url, payload, ct);

            if (!response.IsSuccessStatusCode)
                return Result<PGResponseData>.Failed("خطا در ارتباط با زرین‌پال");

            var data = await response.Content.ReadFromJsonAsync<ZarinpalBeginResponse>(cancellationToken: ct);

            if (data?.Data == null)
                return Result<PGResponseData>.Failed(data?.Errors?.Message ?? "خطای نامشخص");

            var d = data.Data;

            bool success = d.Code == 100 || d.Code == 101;

            return Result<PGResponseData>.Ok(new PGResponseData
            {
                Code = d.Code,
                Authority = d.Authority,
                Fee = d.Fee,
                Url = $"{_options.GatewayBaseUrl}/{d.Authority}",
                ResponseContent = System.Text.Json.JsonSerializer.Serialize(data),
            });
        }
        catch (PaymentGatewayException ex)
        {
            return Result<PGResponseData>.Failed(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Zarinpal BeginAsync Error");
            return Result<PGResponseData>.Failed("خطای سیستمی");
        }
    }

    public async Task<Result<PGVerifyResponseData>> VerifyAsync(PGVerifyRequest request, CancellationToken ct)
    {
        try
        {
            int tenantId = _tenantService.CurrentTenant.TenantId;

            var merchantId = await _configService.GetZarinpalMerchantIdAsync(tenantId, ct);

            var payload = new ZarinpalVerifyRequest
            {
                MerchantId = merchantId,
                Amount = request.Amount,
                Authority = request.Authority
            };

            var url = $"{_options.ApiBaseUrl}/pg/v4/payment/verify.json";

            var response = await _http.PostAsJsonAsync(url, payload, ct);

            if (!response.IsSuccessStatusCode)
                return Result<PGVerifyResponseData>.Failed("خطا در ارتباط با زرین‌پال");

            var data = await response.Content.ReadFromJsonAsync<ZarinpalVerifyResponse>(cancellationToken: ct);

            if (data?.Data == null)
                return Result<PGVerifyResponseData>.Failed(data?.Errors?.Message ?? "پرداخت ناموفق");

            var d = data.Data;

            bool success = d.Code == 100 || d.Code == 101;

            return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
            {
                Code = d.Code.ToString(),
                RefId = d.RefId.ToString(),
                ResponseContent = System.Text.Json.JsonSerializer.Serialize(data),
                FinalSuccess = success,
            });
        }
        catch (PaymentGatewayException ex)
        {
            return Result<PGVerifyResponseData>.Failed(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Zarinpal VerifyAsync Error");
            return Result<PGVerifyResponseData>.Failed("خطای سیستمی");
        }
    }
}