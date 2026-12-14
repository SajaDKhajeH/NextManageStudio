using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Enums;
using Xunit;

namespace Studio.UnitTests.CustomerBalances;

public class CustomerBalanceRulesTests
{
    [Fact]
    public void MinDebt_ImpliesDebtor_AndIsClearedForCreditors()
    {
        var all = CustomerBalanceRules.Validate(new CustomerBalanceFilter { MinDebtExclusive = 500_000 });
        Assert.Equal("debtor", all.Data.Status);
        Assert.Equal(500_000, all.Data.MinDebtExclusive);

        var creditor = CustomerBalanceRules.Validate(new CustomerBalanceFilter { Status = "creditor", MinDebtExclusive = 500_000 });
        Assert.Equal("creditor", creditor.Data.Status);
        Assert.Null(creditor.Data.MinDebtExclusive);
    }

    [Theory]
    [InlineData("1405/12/30")] // 1405 is not a leap year: 30 Esfand does not exist
    [InlineData("1405/13/01")]
    [InlineData("abc")]
    public void InvalidJalaliDate_IsRejected(string value)
        => Assert.False(CustomerBalanceRules.Validate(new CustomerBalanceFilter { RegisteredFrom = value }).Success);

    [Fact]
    public void RegistrationRange_IsInclusive_AsHalfOpenInterval()
    {
        var r = CustomerBalanceRules.Validate(new CustomerBalanceFilter { RegisteredFrom = "۱۴۰۵/۰۱/۰۱", RegisteredTo = "1405/01/02" }).Data;
        Assert.Equal(new DateTime(2026, 3, 21), r.RegisteredFrom);
        Assert.Equal(new DateTime(2026, 3, 23), r.RegisteredToExclusive);
    }

    [Fact]
    public void LeapDay_IsAccepted_AndReversedRangeRejected()
    {
        Assert.True(CustomerBalanceRules.Validate(new CustomerBalanceFilter { RegisteredTo = "1403/12/30" }).Success);
        Assert.False(CustomerBalanceRules.Validate(new CustomerBalanceFilter { RegisteredFrom = "1405/02/01", RegisteredTo = "1405/01/01" }).Success);
    }

    [Fact]
    public void Search_NormalizesDigitsLettersAndPhones()
    {
        var c = CustomerBalanceRules.Validate(new CustomerBalanceFilter { Search = "  ۰۹۱۲ ۰۰۰ ۰۰۰۱ " }).Data;
        Assert.Equal("9120000001", c.MobileDigits);
        var t = CustomerBalanceRules.Validate(new CustomerBalanceFilter { Search = "علي  كريمي" }).Data;
        Assert.Equal("علی کریمی", t.Text);
        Assert.Null(t.MobileDigits);
    }

    [Theory]
    [InlineData("sideways", "debtDesc")]
    [InlineData("all", "bogus")]
    public void UnknownEnums_AreRejected(string status, string sort)
        => Assert.False(CustomerBalanceRules.Validate(new CustomerBalanceFilter { Status = status, Sort = sort }).Success);

    [Fact]
    public void DebtSmsTemplate_RejectsUnknownAndMalformedTokens()
    {
        Assert.True(DebtSmsTemplate.Validate("{{اسم مشتری}} عزیز، {{مبلغ بدهی}} {{واحد پول}}").Success);
        Assert.False(DebtSmsTemplate.Validate("{{شماره کارت}}").Success);
        Assert.False(DebtSmsTemplate.Validate("{{اسم مشتری}").Success);
        Assert.False(DebtSmsTemplate.Validate("  ").Success);
    }

    [Fact]
    public void BalanceVersion_ChangesWithLedger_AndMatchesNetAndRefundableDefinition()
    {
        FamilyLedger Ledger(params LedgerRow[] rows) => new(1, rows, [], []);
        var invoice = new LedgerRow { Id = 1, FamilyId = 1, PayRegard = PayRegards.InvoicePrice, Bed = 1000, MiladiDate = DateTime.Today };
        var a = Ledger(invoice);
        var b = Ledger(invoice, new LedgerRow { Id = 2, FamilyId = 1, PayRegard = PayRegards.CustomerPay, Bes = 400, MiladiDate = DateTime.Today });
        Assert.Equal(CustomerBalanceRules.BalanceVersion(a), CustomerBalanceRules.BalanceVersion(Ledger(invoice)));
        Assert.NotEqual(CustomerBalanceRules.BalanceVersion(a), CustomerBalanceRules.BalanceVersion(b));
        Assert.Equal(600, b.Net); // debtor 600, the same number the page shows as balanceAmount
    }
}
