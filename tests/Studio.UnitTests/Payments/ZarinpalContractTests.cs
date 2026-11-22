using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Config;
using Studio.Application.Common.Models.Payments;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal;
using Studio.Infrastructure.Services.Payments.PG.Zarinpal.Models;
using Studio.Shared.Tenancy;
using System.Net;
using System.Text;
using System.Text.Json;

namespace Studio.UnitTests.Payments;

/// <summary>INFRA-03: the adapter against recorded Zarinpal v4 request/response shapes.</summary>
public class ZarinpalContractTests
{
    private const string BeginOk = """{"data":{"code":100,"message":"Success","authority":"A0000000000000000000000000000wwOGYpd","fee_type":"Merchant","fee":100},"errors":[]}""";
    private const string BeginRefused = """{"data":[],"errors":{"message":"The merchant id is invalid.","code":-9,"validations":[]}}""";
    private const string VerifyOk = """{"data":{"code":100,"message":"Verified","card_hash":"1EBE3EBEBE35C7EC0F8D6EE4F2F859107A87822CA179BC9528767EA7B5489B69","card_pan":"502229******5995","ref_id":201,"fee_type":"Merchant","fee":0},"errors":[]}""";
    private const string VerifyAgain = """{"data":{"code":101,"message":"Verified","ref_id":201},"errors":[]}""";
    private const string VerifyMismatch = """{"data":[],"errors":{"message":"Session is not valid, amounts values is not the same.","code":-50,"validations":[]}}""";

    [Fact]
    public void Requests_use_snake_case()
    {
        var json = JsonSerializer.Serialize(new ZarinpalBeginRequest { MerchantId = "m", Amount = 1000, CallbackUrl = "c", Description = "d" });
        Assert.Contains("\"merchant_id\"", json);
        Assert.Contains("\"callback_url\"", json);
        Assert.Contains("\"merchant_id\"", JsonSerializer.Serialize(new ZarinpalVerifyRequest { MerchantId = "m" }));
    }

    [Fact]
    public void Envelope_reads_object_or_empty_array_members()
    {
        var ok = ZarinpalEnvelope.Parse(BeginOk);
        Assert.True(ok.HasData);
        Assert.Equal(100, ok.DataInt("code"));

        var refused = ZarinpalEnvelope.Parse(BeginRefused);
        Assert.False(refused.HasData);
        Assert.Equal(-9, refused.ErrorCode);
    }

    [Fact]
    public async Task Begin_succeeds_only_with_code_100()
    {
        var ok = await Gateway(BeginOk).BeginAsync(new PGBeginRequest { Amount = 1000 }, default);
        Assert.True(ok.Success);
        Assert.Equal("https://gw/StartPay/A0000000000000000000000000000wwOGYpd", ok.Data.Url);

        var refused = await Gateway(BeginRefused, HttpStatusCode.BadRequest).BeginAsync(new PGBeginRequest { Amount = 1000 }, default);
        Assert.False(refused.Success);
        Assert.Contains("-9", refused.Message);
    }

    [Theory]
    [InlineData(VerifyOk, true, "201")]
    [InlineData(VerifyAgain, true, "201")]
    [InlineData(VerifyMismatch, false, null)]
    public async Task Verify_maps_codes_and_ref_id(string body, bool success, string? refId)
    {
        var result = await Gateway(body).VerifyAsync(new PGVerifyRequest { Amount = 1000, Authority = "A1" }, default);

        Assert.True(result.Success);                 // a definitive answer from the gateway
        Assert.Equal(success, result.Data.FinalSuccess);
        Assert.Equal(refId, result.Data.RefId);
    }

    private static ZarinpalPaymentGateway Gateway(string body, HttpStatusCode status = HttpStatusCode.OK)
        => new(new HttpClient(new Recorded(body, status)),
            NullLogger<ZarinpalPaymentGateway>.Instance,
            Options.Create(new ZarinpalOptions { ApiBaseUrl = "https://api", GatewayBaseUrl = "https://gw/StartPay" }),
            new Config(), new Tenant());

    private sealed class Recorded(string body, HttpStatusCode status) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
            => Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
    }

    private sealed class Config : IPaymentGatewayConfigService
    {
        public Task<string> GetNovinConfigAsync(int tenantId, CancellationToken ct) => Task.FromResult("pin");
        public Task<string> GetZarinpalMerchantIdAsync(int tenantId, CancellationToken ct) => Task.FromResult("merchant");
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = 1 };
    }
}
