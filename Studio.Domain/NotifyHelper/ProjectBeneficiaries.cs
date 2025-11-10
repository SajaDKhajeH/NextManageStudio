namespace Studio.Domain.NotifyHelper;

public class ProjectBeneficiaries
{
    public const string ProjectBeneficiaryCreateProjectKey = "ProjectBeneficiaryCreateProject";
    public const string ProjectBeneficiaryReminderKey = "ProjectBeneficiaryReminder";

    public static string GenerateText(string text, string familyTitle, string doneDate, string projectType,string beneficiaryFullName)
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.StartDate, doneDate)
            .Replace(Keys.ProjectType, projectType)
            .Replace(Keys.BeneficiaryFullName, beneficiaryFullName);
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string BeneficiaryFullName = "{{نام کامل ذی نفع}}";
        public const string StartDate = "{{تاریخ شروع}}";
        public const string ProjectType = "{{نوع پروژه}}";
        public static string GetAllKeys => $"{BeneficiaryFullName}-{FamilyTitle}-{StartDate}-{ProjectType}";
    }
}