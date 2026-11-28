using Studio.Application.Features.Families.Queries.GetFamilies;

namespace Studio.UnitTests.Validation;

/// <summary>SendSms.aspx customer filters: invoice-total range rules.</summary>
public class GetFamiliesQueryValidatorTests
{
    private readonly GetFamiliesQueryValidator _validator = new();

    [Fact]
    public void Defaults_are_valid() => Assert.True(_validator.Validate(new GetFamiliesQuery()).IsValid);

    [Fact]
    public void Valid_range_is_accepted()
        => Assert.True(_validator.Validate(new GetFamiliesQuery { MinInvoiceTotal = 0, MaxInvoiceTotal = 500 }).IsValid);

    [Fact]
    public void Reversed_range_is_rejected()
        => Assert.False(_validator.Validate(new GetFamiliesQuery { MinInvoiceTotal = 900, MaxInvoiceTotal = 100 }).IsValid);

    [Fact]
    public void Negative_values_are_rejected()
        => Assert.False(_validator.Validate(new GetFamiliesQuery { MinInvoiceTotal = -1 }).IsValid);
}
