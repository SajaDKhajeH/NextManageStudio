namespace Studio.Domain.NotifyHelper;

public class FailedProject
{
    public const string FailedProjectKey = "FailedProject";
    public const string FailedProjectReasonKey = "FailedProjectReason";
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
