using Studio.Domain.Entities;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Site;

/// <summary>
/// Which payment methods the website may offer. The server refuses a method the studio has not set up, so a customer can
/// never be sent to a gateway that fails or asked to transfer money to a missing account.
/// </summary>
public static class SitePaymentRules
{
    public const string GatewayNotReady = "تنظیمات درگاه پرداخت آتلیه کامل نیست";
    public const string NoBankAccount = "حداقل یک حساب بانکی با شماره کارت یا شبا که روی سایت نمایش داده شود لازم است";
    public const string UnknownMode = "روش پرداخت معتبر نیست";

    public static bool UsesGateway(SitePaymentMode mode) => mode is SitePaymentMode.Gateway or SitePaymentMode.Both;
    public static bool UsesReceipt(SitePaymentMode mode) => mode is SitePaymentMode.Receipt or SitePaymentMode.Both;

    /// <summary>
    /// The studio's gateway is chosen by <c>PaymentGatewayName</c> and works only with that gateway's own keys
    /// (Zarinpal: <c>MerchentCode</c>; Novin: <c>Novin_CorporationPin</c>). <paramref name="setting"/> reads one setting value.
    /// </summary>
    public static bool IsGatewayReady(Func<string, string> setting)
    {
        var key = setting(SettingKeys.PaymentGatewayName)?.Trim() switch
        {
            "Zarinpal" => SettingKeys.MerchentCode,
            "Novin" => SettingKeys.Novin_CorporationPin,
            _ => null
        };
        return key is not null && !string.IsNullOrWhiteSpace(setting(key));
    }

    /// <summary>An account customers can pay to: shown on the site and with at least one number.</summary>
    public static bool IsUsableAccount(BankAccountProfile account)
        => account is { ShownOnSite: true } && (account.CardNumber is not null || account.Sheba is not null);

    public static Result Check(SitePaymentMode mode, bool gatewayReady, int usableAccounts)
    {
        if (!Enum.IsDefined(mode))
            return Result.Invalid(UnknownMode);
        if (UsesGateway(mode) && !gatewayReady)
            return Result.Invalid(GatewayNotReady);
        if (UsesReceipt(mode) && usableAccounts == 0)
            return Result.Invalid(NoBankAccount);
        return Result.Ok();
    }
}
