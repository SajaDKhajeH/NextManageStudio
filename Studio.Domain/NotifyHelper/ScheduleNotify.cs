
namespace Studio.Domain.NotifyHelper;

public class ScheduleNotify
{
    public const string CancelScheduleKey = "CancelSchedule";
    public const string AfterReservScheduleKey = "AfterReservSchedule";//پس از رزرو نوبت
    public const string CancelScheduleReasonKey = "CancelScheduleReason";
    public const string DepositPaymentReminderKey = "DepositPaymentReminder";
    public const string DepositPaymentExpiredKey = "DepositPaymentExpired";

    public static string GenerateTextForReserv(string text,
        string topicTitle,
        string familyTitle,
        string date,
        string time,
        string customerPanelUrl)
    {
        return text
            .Replace(Constants.Keys.CustomerPanel, customerPanelUrl)
            .Replace(Keys.TopicTitle, topicTitle)
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time);
    }
    public static string GenerateTextForCancel(string text, string familyTitle, string date, string time, string cancelReason)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.UserTitle, familyTitle)
            .Replace(Keys.CancelReason, cancelReason)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time);
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string UserTitle = Constants.Keys.PersonTitle;
        public const string CancelReason = "{{علت لغو}}";
        public const string Date = Constants.Keys.Schedule.Date;
        public const string Time = Constants.Keys.Schedule.Time;
        public const string TopicTitle = Constants.Keys.Schedule.TopicTitle;
        public static string GetAllKeysForCancel => $"{UserTitle}-{Date}-{Time}";
        public static string GetAllKeysForReserv => $"{FamilyTitle}-{TopicTitle}-{Date}-{Time}";
    }
}
