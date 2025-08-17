using Studio.Application.Notifications.Placeholders;

namespace Studio.Application.Notifications.Rendering;

public interface INotificationTemplateRenderer
{
    string Render(string templateText, IDictionary<NotificationPlaceholder, string> values);
}

public sealed class NotificationTemplateRenderer : INotificationTemplateRenderer
{
    public string Render(string templateText, IDictionary<NotificationPlaceholder, string> values)
    {
        if (string.IsNullOrWhiteSpace(templateText) || values is null || values.Count == 0)
            return templateText ?? string.Empty;

        var result = templateText;
        foreach (var kv in values)
        {
            var key = kv.Key.ToTemplateKey();
            var value = kv.Value ?? string.Empty;
            result = result.Replace(key, value);
        }

        return result;
    }
}