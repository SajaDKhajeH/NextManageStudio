namespace Studio.Domain.NotifyHelper;

public class PayUrl
{
    public const string PayUrlKey = "PayUrl";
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
    public static string GeneratePayResultText(string text,
        string familyTitle,
        string reciver,
        string date,
        string time,
        string price)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Reciver, reciver)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time)
            .Replace(Keys.Price, price);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string Url = Constants.Keys.Url;
        public const string Price = Constants.Keys.Price;
        public const string Reciver = "{{دریافت کننده}}";
        public const string Date = Constants.Keys.Date;
        public const string Time = Constants.Keys.Time;
        public static string GetAllPayUrlKeys => $"{FamilyTitle}-{Url}-{Price}";
        public static string GetAllPayResultKeys => $"{FamilyTitle}-{Reciver}-{Price}-{Date}-{Time}";
    }
}
