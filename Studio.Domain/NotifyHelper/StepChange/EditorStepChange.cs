namespace Studio.Domain.NotifyHelper;

public class EditorStepChange
{
    public const string EditorStepChangeToPreKey = "EditorStepChangeToPre";
    public const string EditorStepChangeToPreTitle = "بازگشت در روند آماده سازی فیلم";
    public const string EditorStepChangeToPreUserDesc = "زمانی که از مرحله جلوتر وارد این مرحله می شود این پیام برای شخصی که انتخاب کردید ارسال می شود";
    public const string EditorStepChangeToPreText = "پروژه از مرحله {{مرحله قبل}} وارد مرحله {{مرحله جاری}} شد";

    public const string EditorStepChangeKey = "EditorStepChange";
    public const string EditorStepChangeTitle = "روند آماده سازی فیلم";
    public const string EditorStepChangeUserDesc = "زمانی که پروژه به این مرحله می رسد این پیامک برای خانواده ارسال می شود";
    public const string EditorStepChangeText = "پروژه وارد مرحله {{مرحله جاری}} شد";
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
        public static string GetAllKeysForEditorStepChange => $"{FamilyTitle}-{StepTitle}";
        public static string GetAllKeysForEditorStepChangeToPre => $"{FamilyTitle}-{StepTitle}-{PreStepTitle}";
    }
}
