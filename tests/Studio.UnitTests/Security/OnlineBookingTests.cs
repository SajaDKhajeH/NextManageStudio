using Studio.Application.Features.Schedules.Commands.CreateApointment;

namespace Studio.UnitTests.Security;

/// <summary>SEC-S01: the public booking API never trusts the website's deposit amount.</summary>
public class OnlineBookingTests
{
    private static CreateApointmentValidator Validator() => new(localizer: null!);

    private static CreateApointmentCommand ValidCommand() => new()
    {
        Date = "1410/01/15", // APP-203: online bookings must not be in the past
        Title = "خانواده تست",
        Mobile = "09132391801",
        Duration = 30
    };

    [Fact]
    public void Booking_note_marks_online_bookings_as_unverified()
    {
        var note = OnlineBookingNote.Describe(null!, 0);

        Assert.Equal(OnlineBookingNote.Marker, note);
    }

    [Fact]
    public void Claimed_deposit_is_shown_for_staff_but_marked_as_not_in_the_ledger()
    {
        var note = OnlineBookingNote.Describe("لطفاً صبح", 1_500_000);

        Assert.StartsWith(OnlineBookingNote.Marker, note);
        Assert.Contains("بیعانه اعلام‌شده توسط وب‌سایت", note);
        Assert.Contains("در دفتر مالی ثبت نشده", note);
        Assert.EndsWith("لطفاً صبح", note);
    }

    [Fact]
    public void Longest_allowed_description_still_fits_the_column()
    {
        var note = OnlineBookingNote.Describe(new string('x', OnlineBookingNote.MaxCallerDescriptionLength), decimal.MaxValue);

        Assert.True(note.Length <= 4000, $"note is {note.Length} chars, Schedule.Description is nvarchar(4000)");
    }

    [Fact]
    public void Negative_deposit_is_rejected()
    {
        var command = ValidCommand();
        command.DepositPrice = -1;

        Assert.Contains(Validator().Validate(command).Errors, e => e.PropertyName == nameof(CreateApointmentCommand.DepositPrice));
    }

    [Fact]
    public void Overlong_description_is_rejected()
    {
        var command = ValidCommand();
        command.Desc = new string('x', OnlineBookingNote.MaxCallerDescriptionLength + 1);

        Assert.Contains(Validator().Validate(command).Errors, e => e.PropertyName == nameof(CreateApointmentCommand.Desc));
    }

    [Fact]
    public void A_normal_booking_with_a_claimed_deposit_is_still_accepted()
    {
        var command = ValidCommand();
        command.DepositPrice = 500_000;

        Assert.True(Validator().Validate(command).IsValid);
    }
}
