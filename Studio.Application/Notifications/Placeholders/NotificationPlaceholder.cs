using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Notifications.Placeholders;

/// <summary>
/// تمام Placeholderهای مجاز برای Templateهای اعلان (Notification Templates)
/// </summary>
public enum NotificationPlaceholder
{
    FamilyTitle,
    PersonTitle,
    Price,
    Url,
    RulesUrl,
    MotherName,
    FatherName,
    ChildName,
    Date,
    Time,
    CancelReason,
    ProjectStartDate,
    ProjectType
}

public static class NotificationPlaceholderExtensions
{
    /// <summary>
    /// متن Placeholder که در Template استفاده می‌شود را برمی‌گرداند.
    /// </summary>
    public static string ToTemplateKey(this NotificationPlaceholder placeholder) =>
        placeholder switch
        {
            NotificationPlaceholder.FamilyTitle => NotificationTemplateKeyWords.FamilyTitle,
            NotificationPlaceholder.PersonTitle => NotificationTemplateKeyWords.PersonTitle,
            NotificationPlaceholder.Price => "{{مبلغ}}",
            NotificationPlaceholder.Url => "{{لینک}}",
            NotificationPlaceholder.RulesUrl => ProjectRules.Keys.RulesUrl,
            NotificationPlaceholder.ProjectStartDate => ProjectRules.Keys.StartDate,
            NotificationPlaceholder.ProjectType => ProjectRules.Keys.ProjectType,
            NotificationPlaceholder.MotherName => NotificationTemplateKeyWords.MotherName,
            NotificationPlaceholder.FatherName => NotificationTemplateKeyWords.FatherName,
            NotificationPlaceholder.ChildName => NotificationTemplateKeyWords.ChildName,
            NotificationPlaceholder.Date => "{{تاریخ}}",
            NotificationPlaceholder.Time => "{{ساعت}}",
            NotificationPlaceholder.CancelReason => "{{علت لغو}}",
            _ => throw new ArgumentOutOfRangeException(nameof(placeholder), placeholder, null)
        };
}