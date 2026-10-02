namespace Studio.Domain.NotifyHelper;

public class AlbumStepChange
{
    public const string AlbumStepChangeToPreKey = "AlbumStepChangeToPre";
    public const string AlbumStepChangeToPreTitle = "بازگشت در روند آماده سازی آلبوم";
    public const string AlbumStepChangeToPreUserDesc = "زمانی که از مرحله جلوتر وارد این مرحله می شود این پیام برای شخصی که انتخاب کردید ارسال می شود";
    public const string AlbumStepChangeToPreText = "پروژه از مرحله {{مرحله قبل}} وارد مرحله {{مرحله جاری}} شد";

    public const string AlbumStepChangeKey = "AlbumStepChange";
    public const string AlbumStepChangeTitle = "روند آماده سازی آلبوم";
    public const string AlbumStepChangeUserDesc = "زمانی که پروژه به این مرحله می رسد این پیامک برای خانواده ارسال می شود";
    public const string AlbumStepChangeText = "پروژه وارد مرحله {{مرحله جاری}} شد";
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
        public static string GetAllKeysForAlbumStepChange => $"{FamilyTitle}-{StepTitle}";
        public static string GetAllKeysForAlbumStepChangeToPre => $"{FamilyTitle}-{StepTitle}-{PreStepTitle}";
    }
}
