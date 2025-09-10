using Studio.Application.Notifications.Placeholders;

namespace Studio.Application.Notifications.Templates;

public static class CancelScheduleTemplate
{
    public const string CancelScheduleKey = "CancelSchedule";

    // برای رندر پیام به خانواده
    public static string RenderForFamily(
        string templateText,
        string familyTitle,
        string date,
        string time)
    {
        var values = new Dictionary<NotificationPlaceholder, string>
        {
            [NotificationPlaceholder.FamilyTitle] = familyTitle,
            [NotificationPlaceholder.Date] = date,
            [NotificationPlaceholder.Time] = time
        };

        return Render(templateText, values);
    }

    // برای رندر پیام به پرسنل/کاربر با علت لغو
    public static string RenderForUser(
        string templateText,
        string personTitle,
        string date,
        string time,
        string cancelReason)
    {
        var values = new Dictionary<NotificationPlaceholder, string>
        {
            [NotificationPlaceholder.PersonTitle] = personTitle,
            [NotificationPlaceholder.Date] = date,
            [NotificationPlaceholder.Time] = time,
            [NotificationPlaceholder.CancelReason] = cancelReason
        };

        return Render(templateText, values);
    }

    // لیست Placeholderهای پشتیبانی‌شده برای اعتبارسنجی/مستندسازی
    public static IReadOnlyList<NotificationPlaceholder> Placeholders =>
        new[]
        {
            NotificationPlaceholder.FamilyTitle,
            NotificationPlaceholder.PersonTitle,
            NotificationPlaceholder.Date,
            NotificationPlaceholder.Time,
            NotificationPlaceholder.CancelReason
        };

    // موتور جایگزینی عمومی مبتنی بر Placeholderهای تایپ‌امن
    private static string Render(
        string templateText,
        IDictionary<NotificationPlaceholder, string> values)
    {
        var result = templateText;
        foreach (var kv in values)
            result = result.Replace(kv.Key.ToTemplateKey(), kv.Value);

        return result;
    }
}