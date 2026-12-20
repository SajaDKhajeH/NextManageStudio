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

    /// <summary>
    /// The page's status for a history row: 3 sent, 0 canceled, -1 failed, 1 overdue-unsent, 2 waiting.
    /// Only -1 and 1 are deletable (see <see cref="IsDeletableStatus"/>); the delete command uses the same rule.
    /// </summary>
    public static int StatusOf(DateTime? sentTime, bool canceled, DateTime? failedTime, DateTime sendAt, DateTime now)
        => sentTime != null ? 3
            : canceled ? 0
            : failedTime != null ? -1
            : sendAt < now ? 1
            : 2;

    public static bool IsDeletableStatus(int status) => status == -1 || status == 1;

    public string StatusText
    {
        get
        {
            if (Status == 0)
                return "لغو شده";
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
