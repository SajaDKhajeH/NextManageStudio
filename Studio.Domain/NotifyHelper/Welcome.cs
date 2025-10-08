namespace Studio.Domain.NotifyHelper;

public class Welcome
{
    public const string WelcomeFamilyAfterRegisterKey = "WelcomeFamilyAfterRegister";

    public static string GenerateText(string text, string familyTitle)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public static string GetAllKeys => $"{FamilyTitle}";
    }
}
