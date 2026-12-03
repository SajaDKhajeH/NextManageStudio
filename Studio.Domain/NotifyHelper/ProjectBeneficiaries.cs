namespace Studio.Domain.NotifyHelper;

public class ProjectBeneficiaries
{
    public const string ProjectBeneficiaryCreateProjectKey = "ProjectBeneficiaryCreateProject";
    public const string ProjectBeneficiaryReminderKey = "ProjectBeneficiaryReminder";

    public static string GenerateText(string text,
        string familyTitle,
        string date,
        string time,
        string location,
        string hall,
        string projectType,
        string beneficiaryFullName,
        string fatherMobile,
        string motherMobile,
        string beneficiaryDesc = "")
    {
        return text
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.FatherMobile, fatherMobile)
            .Replace(Keys.MotherMobile, motherMobile)
            .Replace(Keys.FamilyTitle, familyTitle)
            .Replace(Keys.Date, date)
            .Replace(Keys.Time, time)
            .Replace(Keys.Location, location)
            .Replace(Keys.Hall, hall)
            .Replace(Keys.ProjectType, projectType)
            .Replace(Keys.BeneficiaryFullName, beneficiaryFullName)
            .Replace(Keys.BeneficiaryDesc, beneficiaryDesc);
    }

    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string BeneficiaryFullName = "{{نام کامل ذی نفع}}";
        public const string Date = "{{تاریخ}}";
        public const string Time = "{{ساعت}}";
        public const string Location = "{{لوکیشن}}";
        public const string Hall = "{{سالن}}";
        public const string ProjectType = "{{نوع پروژه}}";
        public const string BeneficiaryDesc = "{{توضیح ذی نفع}}";
        public const string FatherMobile = "{{شماره همراه آقا}}";
        public const string MotherMobile = "{{شماره همراه خانم}}";
        public static string GetAllKeys => $"{BeneficiaryFullName}-{FamilyTitle}-{FatherMobile}-{MotherMobile}-{Date}-{Time}-{Location}-{Hall}-{ProjectType}-{BeneficiaryDesc}";
    }
}