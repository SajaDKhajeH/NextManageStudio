namespace Studio.Domain.NotifyHelper;

public class Notification
{
    public static NotificationTemplate CloneTemplate(NotificationTemplate template)
    {
        return new NotificationTemplate
        {
            Active = false,
            Id = Guid.NewGuid(),
            TemplateText = template.TemplateText,
            IsBaseTemplate = false,
            Key = template.Key,
            DescForUser = template.DescForUser,
            Keywords = template.Keywords,
            SendDaysToEvent = template.SendDaysToEvent,
            SendToFather = template.SendToFather,
            SendEmail = template.SendEmail,
            SendSms = template.SendSms,
            Title = template.Title,
            SendToMother = template.SendToMother
        };
    }
}
