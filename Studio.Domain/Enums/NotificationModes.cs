namespace Studio.Domain.Enums;

[Flags]
public enum NotificationModes
{
    None = 0,
    SMS = 1,
    Email = 2,
    PushNotification = 4
}
