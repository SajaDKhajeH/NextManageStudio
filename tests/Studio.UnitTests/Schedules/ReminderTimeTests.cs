using Studio.Domain.Entities;

namespace Studio.UnitTests.Schedules;

/// <summary>APP-202: a rescheduled reminder fires SendHoursToEvent hours BEFORE the new event time.</summary>
public class ReminderTimeTests
{
    [Fact]
    public void Reschedule_moves_the_reminder_before_the_new_event()
    {
        var reminder = new NotificationSchedule("Schedule", 1, new DateTime(2026, 1, 1, 8, 0, 0), templateId: 5)
        {
            SentAt = new DateTime(2026, 1, 1, 8, 0, 0)
        };
        var newEvent = new DateTime(2026, 1, 5, 10, 30, 0);

        reminder.Reschedule(newEvent, hoursBefore: 24);

        Assert.Equal(new DateTime(2026, 1, 4, 10, 30, 0), reminder.SendAt);
        Assert.Null(reminder.SentAt); // sent for the old time → sent again for the new one
        Assert.Equal(NotificationSchedule.ReminderTime(newEvent, 24), reminder.SendAt);
    }

    [Fact]
    public void Cancelled_reminder_is_not_moved()
    {
        var at = new DateTime(2026, 1, 1, 8, 0, 0);
        var reminder = new NotificationSchedule("Schedule", 1, at, templateId: 5) { Canceled = true };

        reminder.Reschedule(at.AddDays(3), hoursBefore: 2);

        Assert.Equal(at, reminder.SendAt);
    }
}
