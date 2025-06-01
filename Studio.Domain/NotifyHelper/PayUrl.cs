namespace Studio.Domain.NotifyHelper;

public class PayUrl
{
    public const string PayUrlKey = "PayUrl";

    public static string GenerateText(string text, string familyTitle, string url, decimal price)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Url, url)
            .Replace(Keys.Price, price.ToString("N0"));
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string Url = "{{لینک}}";
        public const string Price = "{{مبلغ}}";
        public static string GetAllKeys => $"{FamilyTitle}-{Url}-{Price}";
    }
}
