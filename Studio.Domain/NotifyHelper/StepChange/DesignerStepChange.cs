namespace Studio.Domain.NotifyHelper;

public class DesignerStepChange
{
    public const string DesignerStepChangeToPreKey = "DesignerStepChangeToPre";
    public const string DesignerStepChangeToPreTitle = "بازگشت در روند آماده سازی عکس";
    public const string DesignerStepChangeToPreUserDesc = "زمانی که از مرحله جلوتر وارد این مرحله می شود این پیام برای شخصی که انتخاب کردید ارسال می شود";
    public const string DesignerStepChangeToPreText = "پروژه از مرحله {{مرحله قبل}} وارد مرحله {{مرحله جاری}} شد";

    public const string DesignerStepChangeKey = "DesignerStepChange";
    public const string DesignerStepChangeTitle = "روند آماده سازی عکس";
    public const string DesignerStepChangeUserDesc = "زمانی که پروژه به این مرحله می رسد این پیامک برای خانواده ارسال می شود";
    public const string DesignerStepChangeText = "پروژه وارد مرحله {{مرحله جاری}} شد";
    public static string GenerateText(string text, string familyTitle, string stepTitle)
    {
        return text
            .Replace(Keys.StepTitle, stepTitle)
            .Replace(Keys.FamilyTitle, familyTitle);
    }
    public static string GenerateText(string text, string familyTitle, string stepTitle, string preStepTitle)
    {
        return GenerateText(text, familyTitle, stepTitle)
            .Replace(Keys.PreStepTitle, preStepTitle);
    }
    public static class Keys
    {
        public const string FamilyTitle = Constants.Keys.FamilyTitle;
        public const string StepTitle = "{{مرحله جاری}}";
        public const string PreStepTitle = "{{مرحله قبل}}";
        public static string GetAllKeysForDesignerStepChange => $"{FamilyTitle}-{StepTitle}";
        public static string GetAllKeysForDesignerStepChangeToPre => $"{FamilyTitle}-{StepTitle}-{PreStepTitle}";
    }
}
