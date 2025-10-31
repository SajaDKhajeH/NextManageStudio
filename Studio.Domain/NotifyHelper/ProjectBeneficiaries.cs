namespace Studio.Domain.NotifyHelper;

public class ProjectBeneficiaries
{
    public const string ProjectBeneficiaryCreateProjectKey = "ProjectBeneficiaryCreateProject";
    public const string ProjectBeneficiaryReminderKey = "ProjectBeneficiaryReminder";

    public static string GenerateText(string text, string familyTitle, string doneDate, string projectType)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.DoneDate, doneDate)
            .Replace(Keys.ProjectType, projectType);
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string DoneDate = "{{تاریخ انجام پروژه}}";
        public const string ProjectType = "{{نوع پروژه}}";
        public static string GetAllKeys => $"{FamilyTitle}-{DoneDate}-{ProjectType}";
    }
}