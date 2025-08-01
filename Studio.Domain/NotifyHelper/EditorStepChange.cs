namespace Studio.Domain.NotifyHelper;

public class EditorStepChange
{
    public const string EditorStepChangeKey = "EditorStepChange";
    public const string EditorStepChangeToPreKey = "EditorStepChangeToPre";
    public static string GenerateText(string text, string familyTitle, string failedReason)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.FailedProjectReason, failedReason);
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string FailedProjectReason = "{{علت عدم موفقیت}}";
        public static string GetAllKeys => $"{FamilyTitle}-{FailedProjectReason}";
    }
}
