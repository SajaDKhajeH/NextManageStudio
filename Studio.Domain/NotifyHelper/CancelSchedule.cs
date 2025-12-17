
namespace Studio.Domain.NotifyHelper;

public class ScheduleNotify
{
    public const string CancelScheduleKey = "CancelSchedule";
    public const string AfterReservScheduleKey = "AfterReservSchedule";
    public const string CancelScheduleReasonKey = "CancelScheduleReason";
    public const string DepositPaymentReminderKey = "DepositPaymentReminder";
    public const string DepositPaymentExpiredKey = "DepositPaymentExpired";

    public static string GenerateText(string text, string familyTitle, string date, string time)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time);
    }
    public static string GenerateText(string text, string userTitle, string date, string time, string cancelReason)
    {
        return text
            .Replace(Keys.UserTitle, userTitle)
            .Replace(Keys.CancelReason, cancelReason)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time);
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string UserTitle = Constants.Keys.PersonTitle;
        public const string CancelReason = "{{علت لغو}}";
        public const string Date = "{{تاریخ نوبت}}";
        public const string Time = "{{ساعت نوبت}}";
        public static string GetAllKeysForCancel => $"{UserTitle}-{Date}-{Time}";
        public static string GetAllKeysForReserv => $"{FamilyTitle}-{Date}-{Time}";
    }
}
