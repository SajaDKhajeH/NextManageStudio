namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public class GetScheduleDepositStateDto
{
    private GetScheduleDepositStateDto(string date, string time)
    {
        Date = date;
        Time = time;
    }
    public GetScheduleDepositStateDto(string date, string time, long tranAmount) : this(date, time)
    {
        IsPaid = true;
        TranAmount = tranAmount;
    }
    public GetScheduleDepositStateDto(string date, string time, string smsCreatedBy) : this(date, time)
    {
        IsSmsSent = true;
        SmsCreatedBy = smsCreatedBy;
    }
    public static GetScheduleDepositStateDto Empty => new GetScheduleDepositStateDto(null, null);

    public string Date { get; set; }
    public string Time { get; set; }

    public bool IsPaid { get; set; }
    public long TranAmount { get; set; }

    public bool IsSmsSent { get; set; }
    public string SmsCreatedBy { get; set; }
}
