namespace Studio.Domain.NotifyHelper;

public class ScheduleReminder
{
    public const string ScheduleReminderKey = "ScheduleReminder";//یادآوری نوبت
    public const string ScheduleFinalizedKey = "ScheduleFinalized";//قطعی شدن نوبت
    public const string ScheduleTimeChangedKey = "ScheduleTimeChanged";//تغییر زمان نوبت


    public static string GenerateText(string text,
        string topicTitle,
        string familyTitle,
        string date, 
        string time)
    {
        return text
            .Replace(Keys.TopicTitle, topicTitle)
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string Date = Constants.Keys.Schedule.Date;
        public const string Time = Constants.Keys.Schedule.Time;
        public const string TopicTitle = Constants.Keys.Schedule.TopicTitle;
        public static string GetAllKeys => $"{FamilyTitle}-{TopicTitle}-{Date}-{Time}";
    }
}