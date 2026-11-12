using Studio.Application.Common;
using Studio.Application.Features.Transactions.Commands.DeletePayment;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Security;

/// <summary>SEC-F02: who may delete which ledger rows.</summary>
public class PaymentDeletionRulesTests
{
    [Theory]
    [InlineData(PayRegards.CustomerPay)]
    [InlineData(PayRegards.ScheduleDeposit)]
    public void Only_admins_delete_manual_payments(PayRegards regard)
    {
        Assert.True(PaymentDeletionRules.Check(true, regard, isOnlinePayment: false).Success);
        Assert.Equal(ErrorType.Forbidden, PaymentDeletionRules.Check(false, regard, isOnlinePayment: false).ErrorType);
    }

    [Theory]
    [InlineData(PayRegards.InvoicePrice)]
    [InlineData(PayRegards.InvoiceDiscount)]
    public void Invoice_rows_change_only_through_the_invoice(PayRegards regard)
        => Assert.Equal(ErrorType.Conflict, PaymentDeletionRules.Check(true, regard, isOnlinePayment: false).ErrorType);

    [Fact]
    public void Gateway_verified_payments_cannot_be_deleted_even_by_admins()
        => Assert.Equal(ErrorType.Conflict, PaymentDeletionRules.Check(true, PayRegards.CustomerPay, isOnlinePayment: true).ErrorType);
}
