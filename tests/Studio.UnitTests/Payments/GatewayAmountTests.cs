using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Payments;

/// <summary>APP-302: begin and verify send the same Rial amount; the unit is stored.</summary>
public class GatewayAmountTests
{
    [Theory]
    [InlineData(true, 150_000, 1_500_000)]   // Toman tenant: x10
    [InlineData(false, 150_000, 150_000)]    // Rial tenant
    public void Gateway_amount_is_in_rial(bool isToman, decimal price, long expectedRial)
    {
        var op = new OnlinePayment(1, null, price, isToman, "{}", ClientPlatform.PortalWeb);

        Assert.Equal(isToman, op.IsToman);
        Assert.Equal(isToman ? "IRT" : "IRR", op.PriceUnit);
        Assert.Equal(expectedRial, op.GatewayAmountRial());
    }
}
