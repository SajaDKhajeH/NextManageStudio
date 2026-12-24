using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Config;
using Studio.Application.Common.Models.Payments;
using Studio.Infrastructure.Exceptions;
using Studio.Infrastructure.Services.Payments.PG.NovinArian.Models;
using Studio.Shared.PG;
using System.Net.Http.Json;

namespace Studio.Infrastructure.Services.Payments.PG.NovinArian;

public class NovinPaymentGateway : IPaymentGateway
{
    private readonly HttpClient _http;
    private readonly ILogger<NovinPaymentGateway> _logger;
    private readonly IPaymentGatewayConfigService _configService;
    private readonly ICurrentTenantService _tenantService;
    private readonly NovinOptions _options;

    public NovinPaymentGateway(
        HttpClient http,
        ILogger<NovinPaymentGateway> logger,
        IPaymentGatewayConfigService configService,
        ICurrentTenantService tenantService,
        IOptions<NovinOptions> options)
    {
        _http = http;
        _logger = logger;
        _configService = configService;
        _tenantService = tenantService;
        _options = options.Value;
    }

    public async Task<Result<PGResponseData>> BeginAsync(PGBeginRequest request, CancellationToken ct)
    {
        try
        {
            int tenantId = request.TenantId ?? _tenantService.CurrentTenant.TenantId;

            var corporationPin = await _configService.GetNovinConfigAsync(tenantId, ct);

            var payload = new NovinBeginRequest
            {
                CorporationPin = corporationPin,
                Amount = request.Amount,
                OrderId = long.Parse(request.OrderId),
                CallBackUrl = request.CallbackUrl,
                AdditionalData = request.Description ?? "",
                Originator = request.PayerMobile ?? ""
            };

            var url = $"{_options.ApiBaseUrl}/mhipg/api/Payment/NormalSale";

            var response = await _http.PostAsJsonAsync(url, payload, ct);
            var content = (await response.Content.ReadAsStringAsync(ct)) ?? "";

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(content + response.StatusCode);
                return Result<PGResponseData>.Failed($"خطا در ارتباط با درگاه {response.StatusCode}");
            }

            var data = await response.Content.ReadFromJsonAsync<NovinBeginResponse>(cancellationToken: ct);

            if (data == null || data.Status != 0)
            {
                if (!string.IsNullOrEmpty(content))
                    _logger.LogError(content);

                return new Result<PGResponseData>
                {
                    Success = false,
                    Message = data?.Message ?? "خطای نامشخص",
                    Data = new PGResponseData
                    {
                        ResponseContent = content
                    }
                };
            }

            return Result<PGResponseData>.Ok(new PGResponseData
            {
                Authority = data.Token,
                Url = $"{_options.GatewayBaseUrl}/{data.Token}",
                ResponseContent = System.Text.Json.JsonSerializer.Serialize(data)
            });
        }
        catch (PaymentGatewayException ex)
        {
            return Result<PGResponseData>.Failed(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Novin BeginAsync Error");
            return Result<PGResponseData>.Failed("خطای سیستمی");
        }
    }

    public async Task<Result<PGVerifyResponseData>> VerifyAsync(PGVerifyRequest request, CancellationToken ct)
    {
        try
        {
            int tenantId = request.TenantId ?? _tenantService.CurrentTenant.TenantId;

            var corporationPin = await _configService.GetNovinConfigAsync(tenantId, ct);

            var payload = new NovinVerifyRequest
            {
                CorporationPin = corporationPin,
                Token = request.Authority
            };

            var url = $"{_options.ApiBaseUrl}/mhipg/api/Payment/confirm";

            var response = await _http.PostAsJsonAsync(url, payload, ct);

            string content = (await response.Content.ReadAsStringAsync(ct)) ?? "";

            if (!response.IsSuccessStatusCode)
            {
                _logger.LogError(content + response.StatusCode);
                return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
                {
                    ResponseContent = content + response.StatusCode,
                    FinalSuccess = false,
                    FinalMessage = "خطا در ارتباط با درگاه"
                });
            }

            var data = await response.Content.ReadFromJsonAsync<NovinVerifyResponse>(cancellationToken: ct);

            if (data == null || data.Status != 0)
            {
                if (!string.IsNullOrEmpty(content))
                    _logger.LogError(content);

                return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
                {
                    Code = (data?.Status ?? -1001).ToString(),
                    RefId = (data?.RRN ?? 0).ToString(),
                    ResponseContent = content,
                    FinalSuccess = false,
                    FinalMessage = $"پرداخت ناموفق - {data?.Status}"
                });
            }

            return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
            {
                Code = data.Token,
                RefId = data.RRN.ToString(),
                ResponseContent = content,
                FinalSuccess = true
            });
        }
        catch (PaymentGatewayException ex)
        {
            return Result<PGVerifyResponseData>.Failed(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Novin VerifyAsync Error");
            return Result<PGVerifyResponseData>.Failed("خطای سیستمی");
        }
    }
}