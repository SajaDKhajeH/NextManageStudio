using Studio.Domain.Enums;

namespace Studio.Application.Features.Transactions;

/// <summary>
/// What a verified online payment is for (APP-300). Payments started from a short link carry it on the link; payments
/// started from the customer panel (<c>CustomerCreateOnlinePayment</c>) have <b>no</b> short link and are a general
/// customer payment against the family's debt. Must never dereference a missing link — that crash lost the ledger
/// entry after the gateway had already taken the money.
/// </summary>
public static class OnlinePaymentPurpose
{
    public static (PayRegards PayRegard, long? ScheduleId) Resolve(Domain.Entities.ShortUrl shortUrl) // shortUrl may be null (customer panel)
        => shortUrl?.ShortUrlType == ShortUrlTypes.ScheduleDeposit
            ? (PayRegards.ScheduleDeposit, shortUrl.TypeEntityId)
            : (PayRegards.CustomerPay, null);
}
