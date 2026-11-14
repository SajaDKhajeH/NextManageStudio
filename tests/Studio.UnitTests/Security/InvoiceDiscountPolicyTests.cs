using Studio.Application.Common;
using Studio.Application.Features.Invoices;

namespace Studio.UnitTests.Security;

/// <summary>SEC-F01: percent and absolute discounts are bounded by the total and by the user's allowance.</summary>
public class InvoiceDiscountPolicyTests
{
    [Theory]
    [InlineData(1000, 10, 0, 100)]   // percent wins
    [InlineData(1000, 0, 250, 250)]  // absolute amount
    [InlineData(1000, 0, 0, 0)]
    public void Discount_amount(decimal sum, decimal percent, decimal price, decimal expected)
        => Assert.Equal(expected, InvoiceDiscountPolicy.DiscountAmount(sum, percent, price));

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(101, 0)]
    [InlineData(0, -5)]
    public void Out_of_range_values_are_invalid(decimal percent, decimal price)
        => Assert.Equal(ErrorType.Validation, InvoiceDiscountPolicy.Check(1000, percent, price, isAdmin: true, 100).ErrorType);

    [Fact]
    public void A_discount_above_the_total_is_invalid_even_for_admins()
        => Assert.Equal(ErrorType.Validation, InvoiceDiscountPolicy.Check(1000, 0, 1001, isAdmin: true, 100).ErrorType);

    [Theory]
    [InlineData(10, 0, true)]     // 10% ≤ 10%
    [InlineData(11, 0, false)]    // 11% > 10%
    [InlineData(0, 100, true)]    // 100 of 1000 = 10%
    [InlineData(0, 101, false)]   // absolute amount above the allowance (was never checked)
    [InlineData(100, 0, false)]   // 100% (was possible without a project)
    public void Non_admin_is_capped_by_the_allowance_for_percent_and_amount(decimal percent, decimal price, bool allowed)
    {
        var result = InvoiceDiscountPolicy.Check(1000, percent, price, isAdmin: false, maxAllowedPercent: 10);

        Assert.Equal(allowed, result.Success);
        if (!allowed) Assert.Equal(ErrorType.Forbidden, result.ErrorType);
    }

    [Fact]
    public void No_discount_needs_no_allowance()
        => Assert.True(InvoiceDiscountPolicy.Check(1000, 0, 0, isAdmin: false, maxAllowedPercent: 0).Success);

    [Fact]
    public void Admin_may_discount_up_to_the_total()
        => Assert.True(InvoiceDiscountPolicy.Check(1000, 100, 0, isAdmin: true, maxAllowedPercent: 0).Success);

    [Fact]
    public void Any_discount_on_a_zero_total_counts_as_100_percent()
        => Assert.False(InvoiceDiscountPolicy.Check(0, 0, 0.01m, isAdmin: false, maxAllowedPercent: 99).Success);
}
