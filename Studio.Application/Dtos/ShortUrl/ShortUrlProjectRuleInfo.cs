namespace Studio.Application.Dtos.ShortUrl;

public class ShortUrlProjectRuleInfo
{
    public long CustomerId { get; set; }
    public long? ProjectId { get; set; }
    public long? ScheduleId { get; set; }
}