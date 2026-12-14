using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

/// <summary>The date and time a given number of hours before an appointment, for the payment modal.</summary>
public static class DepositReminderSuggestion
{
    /// <summary>
    /// <c>null</c> when the appointment has no readable date or time, or that moment is not in the future (a past
    /// payment deadline would cancel the appointment at once). All values are studio wall-clock (Tehran).
    /// </summary>
    public static (string Date, string Time)? Before(string appointmentDate, TimeSpan? appointmentTime, int hours, DateTime now)
    {
        var date = new PersianDate(appointmentDate);
        if (appointmentTime is not { } time || !date.HasDate || !date.IsValidDate)
            return null;

        var moment = date.MiladiDate.Value.Date + time - TimeSpan.FromHours(hours);
        return moment > now ? (moment.ToShamsi(), moment.TimeOfDay.ToTime()) : null;
    }
}
