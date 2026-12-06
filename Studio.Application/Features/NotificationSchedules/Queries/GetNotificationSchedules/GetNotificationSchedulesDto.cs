namespace Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedules;

public class GetNotificationSchedulesDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string SendAtDate { get; set; }
    public string SendAtTime { get; set; }
    public string CreationDate { get; set; }
}