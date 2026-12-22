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
            int tenantId = request.TenantId ?? _tenantService.CurrentTenant.TenantId;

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
            // INFRA-03: Zarinpal answers errors with 4xx AND a JSON body — read it either way.
            var content = await response.Content.ReadAsStringAsync(ct);
            var envelope = ZarinpalEnvelope.Parse(content);

            var code = envelope.DataInt("code");
            var authority = envelope.DataString("authority");
            if (!envelope.HasData || code != 100 || string.IsNullOrEmpty(authority))
            {
                _logger.LogWarning("Zarinpal payment request refused: HTTP {StatusCode}, code {Code}, error {ErrorCode}",
                    (int)response.StatusCode, code, envelope.ErrorCode);
                // INFRA-03: was Ok(...) with an unusable URL whenever data existed, whatever the code.
                return Result<PGResponseData>.Failed(envelope.FailureMessage(
                    response.IsSuccessStatusCode ? "پرداخت توسط زرین‌پال پذیرفته نشد" : "خطا در ارتباط با زرین‌پال"));
            }

            return Result<PGResponseData>.Ok(new PGResponseData
            {
                Code = code.Value,
                Authority = authority,
                Fee = envelope.DataInt("fee") ?? 0,
                Url = $"{_options.GatewayBaseUrl}/{authority}",
                ResponseContent = content,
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
            int tenantId = request.TenantId ?? _tenantService.CurrentTenant.TenantId;

            var merchantId = await _configService.GetZarinpalMerchantIdAsync(tenantId, ct);

            var payload = new ZarinpalVerifyRequest
            {
                MerchantId = merchantId,
                Amount = request.Amount,
                Authority = request.Authority
            };

            var url = $"{_options.ApiBaseUrl}/pg/v4/payment/verify.json";

            var response = await _http.PostAsJsonAsync(url, payload, ct);
            var content = await response.Content.ReadAsStringAsync(ct);
            var envelope = ZarinpalEnvelope.Parse(content);

            if (!envelope.HasData)
            {
                // A definitive gateway answer (not paid / amount mismatch / expired) is a final "not successful";
                // only a transport problem without a parseable answer is a failure the caller may retry.
                if (envelope.ErrorCode.HasValue)
                {
                    return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
                    {
                        Code = envelope.ErrorCode.Value.ToString(),
                        ResponseContent = content,
                        FinalSuccess = false,
                        FinalMessage = envelope.FailureMessage("پرداخت ناموفق")
                    });
                }
                return Result<PGVerifyResponseData>.Failed(envelope.FailureMessage("خطا در ارتباط با زرین‌پال"));
            }

            var code = envelope.DataInt("code");
            bool success = code == 100 || code == 101; // 101 = already verified

            return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
            {
                Code = code?.ToString(),
                RefId = envelope.DataLong("ref_id")?.ToString(), // INFRA-03: was always 0 (RefId never bound)
                ResponseContent = content,
                FinalSuccess = success,
                FinalMessage = success ? null : envelope.FailureMessage("پرداخت ناموفق")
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