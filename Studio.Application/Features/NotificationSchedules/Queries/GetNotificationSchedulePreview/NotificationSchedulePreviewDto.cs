namespace Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedulePreview;

public static class NotificationSchedulePreviewStatus
{
    /// <summary>Recipients below would receive the SMS.</summary>
    public const string WillSend = "willSend";
    /// <summary>The worker would mark the row done without sending anything (no recipient path for this message type).</summary>
    public const string NothingToSend = "nothingToSend";
    /// <summary>The worker would cancel the row instead of sending (see <see cref="NotificationSchedulePreviewDto.Reason"/>).</summary>
    public const string WillCancel = "willCancel";
    /// <summary>The row is already cancelled.</summary>
    public const string Canceled = "canceled";
    /// <summary>The row is held and needs data review; the worker skips it.</summary>
    public const string Held = "held";
}

public class NotificationSchedulePreviewDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    /// <summary>Planned send time stored on the row (Shamsi date-time).</summary>
    public string SendAtDate { get; set; }
    /// <summary>When the worker would actually deliver it, given the current data and the 09:00–22:00 sending window.</summary>
    public string EstimatedSendDate { get; set; }
    public string Status { get; set; }
    public string Reason { get; set; }
    public List<NotificationSchedulePreviewRecipientDto> Recipients { get; set; } = [];
    /// <summary>True when "send now" is allowed (pending, has recipients, not an appointment reminder).</summary>
    public bool CanSendNow { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string EntityName { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public string TemplateKey { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public DateTime SendAt { get; set; }
}

public class NotificationSchedulePreviewRecipientDto
{
    public string PersonTitle { get; set; }
    /// <summary>پدر / مادر / عوامل پروژه</summary>
    public string Relation { get; set; }
    public string Mobile { get; set; }
    /// <summary>Text with the data as it is now; it can still change until delivery.</summary>
    public string Text { get; set; }
    /// <summary>A notification for this person already exists for this row; the worker will not send it again.</summary>
    public bool AlreadySent { get; set; }
}
