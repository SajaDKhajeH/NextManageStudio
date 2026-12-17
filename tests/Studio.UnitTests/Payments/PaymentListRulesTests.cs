using Studio.Application.Features.Transactions.Queries.GetPayments;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Payments;

public class PaymentListRulesTests
{
    [Fact]
    public void Type_selects_the_ledger_rows_and_omitting_it_keeps_receipts_only()
    {
        PayRegards[] receipts = [PayRegards.CustomerPay, PayRegards.ScheduleDeposit];
        Assert.Equal(receipts, PaymentListRules.RegardsOf(null));
        Assert.Equal(receipts, PaymentListRules.RegardsOf(PaymentListType.Received));
        Assert.Equal([PayRegards.CreditRefund], PaymentListRules.RegardsOf(PaymentListType.Refund));
        Assert.Equal([.. receipts, PayRegards.CreditRefund], PaymentListRules.RegardsOf(PaymentListType.All));
    }

    [Theory]
    [InlineData(0, 500, 500)]    // receipt
    [InlineData(300, 0, -300)]   // refund
    [InlineData(-300, 0, 300)]   // reversal of a refund
    [InlineData(0, -500, -500)]  // reversal of a receipt
    public void Signed_amount_is_positive_for_money_in(decimal bed, decimal bes, decimal expected)
        => Assert.Equal(expected, PaymentListRules.SignedAmount(bed, bes));
}
