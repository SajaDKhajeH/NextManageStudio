using Studio.Application.Features.Tenants;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.Commands.UpdateTenant;

namespace Studio.UnitTests.Tenancy;

public class TenantBirthDateTests
{
    [Theory]
    [InlineData("1365/04/21", "1365/04/21")]
    [InlineData("۱۳۶۵/۴/۱", "1365/04/01")]
    [InlineData("1399/12/30", "1399/12/30")] // leap year
    public void A_real_day_is_stored_as_a_date_and_shown_again_as_it_was_entered(string entered, string shown)
        => Assert.Equal(shown, TenantBirthDate.Format(TenantBirthDate.Parse(entered)));

    [Fact]
    public void The_stored_day_is_the_gregorian_one()
        => Assert.Equal(new DateOnly(1986, 7, 12), TenantBirthDate.Parse("1365/04/21"));

    [Theory]
    [InlineData("1400/12/30")] // not a leap year
    [InlineData("1365/13/01")]
    [InlineData("1365/00/10")]
    [InlineData("1365/07/31")]
    [InlineData("1986/07/12")] // Gregorian: in the future as a Jalali year
    [InlineData("1299/01/01")]
    [InlineData("99999/01/01")]
    [InlineData("abc")]
    public void Anything_else_is_refused_on_both_forms(string value)
    {
        var create = new CreateTenantCommand("نام", "09121111111", "a.test", "آتلیه", "", BirthDate: value);
        var update = new UpdateTenantCommand(1, "نام", "09121111111", "a.test", "آتلیه", "", "", "", "", "", "", true, BirthDate: value);

        Assert.Equal(TenantBirthDate.InvalidMessage, Assert.Single(new CreateTenantCommandValidator().Validate(create).Errors).ErrorMessage);
        Assert.Equal(TenantBirthDate.InvalidMessage, Assert.Single(new UpdateTenantCommandValidator().Validate(update).Errors).ErrorMessage);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public void It_is_optional(string? value)
    {
        Assert.True(TenantBirthDate.IsValid(value!));
        Assert.Null(TenantBirthDate.Parse(value!));
        Assert.Null(TenantBirthDate.Format(null));
    }
}
