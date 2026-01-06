namespace Studio.Domain.NotifyHelper;

public class PayUrl
{
    public const string SchedulePayUrlKey = "SchedulePayUrl";
    public const string InvoicePayUrlKey = "InvoicePayUrl";
    public const string PayResultKey = "PayResult";

    public static string GeneratePayUrlText(string text,
        string familyTitle,
        string url,
        string price)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Url, url)
            .Replace(Keys.Price, price);
    }
    public static string GenerateSchedulePayUrlText(string text,
      string scheduleDate,
      string scheduleTime)
    {
        return text
            .Replace(Keys.ScheduleDate, scheduleDate)
            .Replace(Keys.ScheduleTime, scheduleTime);
    }
    public static string GeneratePayResultText(string text,
        string familyTitle,
        string receiver,
        string date,
        string time,
        string price)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Receiver, receiver)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time)
            .Replace(Keys.Price, price);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string Url = Constants.Keys.Url;
        public const string Price = Constants.Keys.Price;
        public const string Receiver = "{{دریافت کننده}}";
        public const string Date = Constants.Keys.Date;
        public const string Time = Constants.Keys.Time;
        public const string ScheduleDate = ScheduleReminder.Keys.Date;
        public const string ScheduleTime = ScheduleReminder.Keys.Time;
        public static string GetAllPayInvoiceUrlKeys => $"{FamilyTitle}-{Url}-{Price}";
        public static string GetAllPayScheduleUrlKeys => $"{FamilyTitle}-{ScheduleDate}-{ScheduleTime}-{Url}-{Price}";
        public static string GetAllPayResultKeys => $"{FamilyTitle}-{Receiver}-{Price}-{Date}-{Time}";
    }
}
