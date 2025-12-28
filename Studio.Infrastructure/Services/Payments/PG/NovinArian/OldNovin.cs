using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Shared.PG;
using System.Net.Http.Json;
using System.Text.Json;

namespace Studio.Infrastructure.Services.Payments.PG.NovinArianPG
{
    /*
    public class OldNovin : IPaymentGateway
    {
        private const string ApiBaseUrl = "https://pna.shaparak.ir";
        private const string GatewayBaseUrl = "https://pna.shaparak.ir/mhui/home/index";

        private readonly HttpClient _http;
        private ILogger<OldNovin> _logger;
        public OldNovin(ILogger<OldNovin> logger)
        {
            _http = new HttpClient();
            _logger = logger;
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="p">
        ///var request = new
        //{
        //    CorporationPin = _config["Novin:MerchantId"],
        //    TerminalId = _config["Novin:TerminalId"],
        //    Amount = (long)p.Amount,
        //    OrderId = (string)p.OrderId,
        //    CallBackUrl = (string)p.CallbackUrl,
        //    AdditionalData = "",-optional
        //    Originator = ""//mobile-optional
        //};
        /// </param>
        /// <param name="ct"></param>
        /// <returns></returns>
        public async Task<Result<PGResponseData>> BeginAsync(dynamic p, CancellationToken ct)
        {
            try
            {


                string req = $"{ApiBaseUrl}/mhipg/api/Payment/NormalSale";
                var json = JsonSerializer.Serialize(p);
                var sc = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var response = await _http.PostAsJsonAsync(req, sc, ct);
                if (!response.IsSuccessStatusCode)
                    return Result<PGResponseData>.Failed("خطا در ارتباط با درگاه");

                var data = await response.Content.ReadFromJsonAsync<NovinBeginResponse>();

                if (data == null || data.Status != 0)
                    return Result<PGResponseData>.Failed(data?.Message ?? "خطای نامشخص");

                
                return Result<PGResponseData>.Ok(new PGResponseData
                {
                    Authority = data.Token,
                    Url = $"{GatewayBaseUrl}/{data.Token}"
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "");
                return Result<PGResponseData>.Failed(ex.Message);
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <param name="p">
        ///var request = new
        //{
        //    CorporationPin = _config["Novin:TerminalId"],
        //    Token = (string)p.Token,
        //};
        /// </param>
        /// <param name="ct"></param>
        /// <returns></returns>
        public async Task<Result<PGVerifyResponseData>> VerifyAsync(dynamic p, CancellationToken ct)
        {
            try
            {
                var req = $"{ApiBaseUrl}/mhipg/api/Payment/confirm";

                var json = JsonSerializer.Serialize(p);
                var sc = new StringContent(json, System.Text.Encoding.UTF8, "application/json");
                var response = await _http.PostAsJsonAsync(req, sc, ct);

                if (!response.IsSuccessStatusCode)
                    return Result<PGVerifyResponseData>.Failed("خطا در ارتباط با درگاه");

                var content = await response.Content.ReadAsStringAsync(ct);
                var data = await response.Content.ReadFromJsonAsync<NovinVerifyResponse>();

                if (data == null || data.Status != 0)
                    return Result<PGVerifyResponseData>.Failed($"پرداخت ناموفق-{data?.Status ?? -1001}");

                return Result<PGVerifyResponseData>.Ok(new PGVerifyResponseData
                {
                    RefId = data.RRN.ToString(),
                    ResponseContent = content
                });
            }
            catch (Exception ex)
            {
                return Result<PGVerifyResponseData>.Failed(ex.Message);
            }
        }

        private class NovinBeginResponse
        {
            public int Status { get; set; }
            public string Message { get; set; }
            public string Token { get; set; }
        }

        private class NovinVerifyResponse
        {
            public int Status { get; set; }
            public string? CardNumberMasked { get; set; }
            /// <summary>
            /// شماره مرجع تراکنش
            /// </summary>
            public long RRN { get; set; }
            public string? Token { get; set; }
        }
    }
    */
}
