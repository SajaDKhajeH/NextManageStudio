namespace Studio.Application.Features.Notification
{
    public class NotificationConfig
    {
        public static bool IsValidTimeForSendNotification()
        {
            return DateTime.Now.Hour > 8 || DateTime.Now.Hour < 22;
        }
    }
}
