using Studio.Application.Features.MyDesk;

namespace Studio.UnitTests;

public class MyDeskTextTests
{
    [Theory]
    [InlineData("خانواده احمدی 09121234567", "خانواده احمدی")]
    [InlineData("احمدی (۰۹۱۲ ۱۲۳ ۴۵۶۷)", "احمدی")]
    [InlineData("+98-912-123-4567 احمدی", "احمدی")]
    [InlineData("کودک ۲٬۵۰۰٬۰۰۰ تومان", "کودک تومان")]
    [InlineData("پکیج 2,500,000", "پکیج")]
    [InlineData("سالن 2، طبقه ۱۲", "سالن 2، طبقه ۱۲")]
    [InlineData("خانواده احمدی", "خانواده احمدی")]
    [InlineData("", "")]
    [InlineData(null, null)]
    public void A_phone_number_or_amount_in_a_title_is_dropped(string? title, string? shown)
        => Assert.Equal(shown, MyDeskText.WithoutNumbers(title));

    /// <summary>A new field on the desk is a decision about privacy: add it here only after checking what it can hold.</summary>
    [Fact]
    public void The_desk_returns_only_these_fields()
    {
        static string Fields(Type type) => string.Join(" ", type.GetProperties().Select(x => x.Name));
        Assert.Equal("TrackId DetailId FamilyTitle TypeTitle DueDate DueTime IsToday IsOverdue", Fields(typeof(MyDeskFollowupDto)));
        Assert.Equal("Id Date Start End Duration FamilyTitle ProjectTypes Location Hall Roles", Fields(typeof(MyDeskTimeDto)));
        Assert.Equal("Id Date Start End Location Hall Appointments", Fields(typeof(MyDeskShiftDto)));
        Assert.Equal("Id Start End FamilyTitle ProjectType", Fields(typeof(MyDeskAppointmentDto)));
    }
}
