namespace Studio.Domain.NotifyHelper;

public class InvoiceUrl
{
    public const string InvoiceUrlKey = "InvoiceUrl";

    public static string GenerateText(
        string text,
        string familyTitle,
        string invoiceUrl,
        string modPrice, 
        string sumDiscount, 
        string sumPrice)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.InvoiceUrl, invoiceUrl)
            .Replace(Keys.ModPrice, modPrice)
            .Replace(Keys.SumDiscount, sumDiscount)
            .Replace(Keys.SumPrice, sumPrice);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string InvoiceUrl = "{{لینک فاکتور}}";
        public const string ModPrice = "{{مانده حساب}}";
        public const string SumDiscount = "{{مجموع تخفیف}}";
        public const string SumPrice = "{{مجموع فاکتور}}";
        public static string GetAllKeys => $"{FamilyTitle}-{InvoiceUrl}-{ModPrice}-{SumDiscount}-{SumPrice}";
    }
}