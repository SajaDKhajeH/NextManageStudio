using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Commands.CreateApointment;

/// <summary>Booking description for public (website) appointments — SEC-S01.</summary>
public static class OnlineBookingNote
{
    public const string Marker = "[رزرو آنلاین از وب‌سایت - هویت و پرداخت تأیید نشده]";

    /// <summary>Max length of the caller's own description (Schedule.Description is nvarchar(4000)).</summary>
    public const int MaxCallerDescriptionLength = 3500;

    /// <summary>
    /// Marker + claimed deposit (for staff to verify; never posted to the ledger) + the caller's description.
    /// </summary>
    public static string Describe(string callerDescription, decimal claimedDeposit)
    {
        var note = Marker;
        if (claimedDeposit > 0)
            note += $" بیعانه اعلام‌شده توسط وب‌سایت: {claimedDeposit.ToFinanPrice()} (در دفتر مالی ثبت نشده؛ پس از تأیید، از بخش پرداخت‌ها ثبت شود)";

        return string.IsNullOrWhiteSpace(callerDescription)
            ? note
            : note + Environment.NewLine + callerDescription.Trim();
    }
}
