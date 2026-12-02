namespace Studio.Domain.NotifyHelper;

public class ProjectRules
{
    public const string ProjectRulesKey = "ProjectRules";
    public static string GenerateText(string text, string familyTitle, string projectType, string startDate)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.ProjectType, projectType)
            .Replace(Keys.StartDate, startDate);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string RulesUrl = "{{لینک قوانین}}";
        public const string ProjectType = "{{نوع پروژه}}";
        public const string StartDate = "{{تاریخ انجام پروژه}}";
        public static string GetAllKeys => $"{FamilyTitle}-{ProjectType}-{StartDate}-{RulesUrl}";
    }
}