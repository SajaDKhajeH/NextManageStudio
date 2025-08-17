using Studio.Application.Notifications.Placeholders;
using Studio.Application.Notifications.Rendering;

namespace Studio.Application.Notifications.Templates;

public static class BirthdayTemplate
{
    public const string BirthdayKey = "Birthday";

    // نمونه: "خانواده {{عنوان خانواده}} عزیز، تولد فرزند دلبندتان مبارک."
    public static string RenderForFamily(
        string templateText,
        string familyTitle,
        string motherName,
        string fatherName,
        INotificationTemplateRenderer renderer)
    {
        var values = new Dictionary<NotificationPlaceholder, string>
        {
            [NotificationPlaceholder.FamilyTitle] = familyTitle,
            [NotificationPlaceholder.MotherName] = motherName,
            [NotificationPlaceholder.FatherName] = fatherName
        };

        return renderer.Render(templateText, values);
    }

    public static IReadOnlyList<NotificationPlaceholder> Placeholders => new[]
    {
        NotificationPlaceholder.FamilyTitle,
        NotificationPlaceholder.MotherName,
        NotificationPlaceholder.FatherName
    };
}