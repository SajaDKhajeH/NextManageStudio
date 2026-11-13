using Studio.Domain.Entities;
using Studio.Domain.Entities.Invoices;
using Studio.Domain.Enums;

namespace Studio.UnitTests.Invoices;

/// <summary>APP-304: the invoice's ledger rows follow its family; linked payments block the move.</summary>
public class InvoiceChangeFamilyTests
{
    private static Invoice InvoiceWith(params PayRegards[] rows) => new()
    {
        FamilyId = 1,
        Payments = rows.Select(r => new Transaction { PayRegard = r, FamilyId = 1 }).ToList()
    };

    [Fact]
    public void Price_and_discount_rows_move_with_the_invoice()
    {
        var invoice = InvoiceWith(PayRegards.InvoicePrice, PayRegards.InvoiceDiscount);

        Assert.Null(invoice.ChangeFamily(2));
        Assert.Equal(2, invoice.FamilyId);
        Assert.All(invoice.Payments, p => Assert.Equal(2, p.FamilyId));
    }

    [Fact]
    public void Linked_payment_blocks_the_change()
    {
        var other = Enum.GetValues<PayRegards>().First(r => r != PayRegards.InvoicePrice && r != PayRegards.InvoiceDiscount);
        var invoice = InvoiceWith(PayRegards.InvoicePrice, other);

        Assert.NotNull(invoice.ChangeFamily(2));
        Assert.Equal(1, invoice.FamilyId);
        Assert.All(invoice.Payments, p => Assert.Equal(1, p.FamilyId));
    }
}
