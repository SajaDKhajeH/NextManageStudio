namespace Studio.Domain.NotifyHelper;

public class ScheduleReminder
{
    public const string ScheduleReminderKey = "ScheduleReminder";
    public const string ScheduleFinalizedKey = "ScheduleFinalized";
    public const string ScheduleTimeChangedKey = "ScheduleTimeChanged";


    public static string GenerateText(string text, string familyTitle, string date, string time)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string Date = "{{تاریخ نوبت}}";
        public const string Time = "{{ساعت نوبت}}";
        public static string GetAllKeys => $"{FamilyTitle}-{Date}-{Time}";
    }
}