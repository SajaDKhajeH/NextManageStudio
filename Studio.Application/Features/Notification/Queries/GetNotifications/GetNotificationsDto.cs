namespace Studio.Application.Features.Notification.Queries.GetNotifications;

public class GetNotificationsDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Text { get; set; }
    public string Mobile { get; set; }
    public string CreationDateTime { get; set; }
    public string Creator { get; set; }
    public string SendDateTime { get; set; }
    public int Status { get; set; }
    /// <summary>Why sending failed; filled only for failed rows (<see cref="Status"/> = -1).</summary>
    public string FailedText { get; set; }
    public string StatusText
    {
        get
        {
            if (Status == -1)
                return "خطا";
            if (Status == 1)
                return "ارسال نشده";
            if (Status == 2)
                return "درانتظارارسال";
            if (Status == 3)
                return "ارسال شده";

            return "نامشخص";
        }
    }
}
