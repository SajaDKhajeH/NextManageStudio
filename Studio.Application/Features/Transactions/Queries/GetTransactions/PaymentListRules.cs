using Studio.Domain.Enums;

namespace Studio.Application.Features.Transactions.Queries.GetPayments;

/// <summary>Which money movements the payments list returns.</summary>
public enum PaymentListType
{
    All = 0,
    /// <summary>Received from the customer.</summary>
    Received = 1,
    /// <summary>Paid back to the customer (<see cref="PayRegards.CreditRefund"/>).</summary>
    Refund = 2
}

/// <summary>Pure rules of <see cref="GetPaymentsQueryHandler"/>.</summary>
public static class PaymentListRules
{
    private static readonly PayRegards[] Receipts = [PayRegards.CustomerPay, PayRegards.ScheduleDeposit];

    /// <summary>A request without a type keeps the list's original content (receipts only).</summary>
    public static PayRegards[] RegardsOf(PaymentListType? type) => type switch
    {
        PaymentListType.All => [.. Receipts, PayRegards.CreditRefund],
        PaymentListType.Refund => [PayRegards.CreditRefund],
        _ => Receipts
    };

    public static PaymentListType KindOf(PayRegards regard)
        => regard == PayRegards.CreditRefund ? PaymentListType.Refund : PaymentListType.Received;

    /// <summary>
    /// Positive = money into the studio, negative = out. A reversal (void or bounced cheque) carries the opposite sign of
    /// the row it cancels, so sums net to zero.
    /// </summary>
    public static decimal SignedAmount(decimal bedPrice, decimal besPrice) => besPrice - bedPrice;
}
