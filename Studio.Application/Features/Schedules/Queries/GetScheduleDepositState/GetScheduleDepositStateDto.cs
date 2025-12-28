namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public class GetScheduleDepositStateDto
{
    public void SetTransaction(string date, string time, long tranAmount)
    {
        Date = date;
        Time = time;
        IsPaid = true;
        TranAmount = tranAmount;
    }
    public void SetSms(string date, string time, string smsCreatedBy)
    {
        Date = date;
        Time = time;
        IsSmsSent = true;
        SmsCreatedBy = smsCreatedBy;
    }

    public string Date { get; set; }
    public string Time { get; set; }

    public bool IsPaid { get; set; }
    public long TranAmount { get; set; }

    public bool IsSmsSent { get; set; }
    public string SmsCreatedBy { get; set; }

    public void SetNotifText(string reminderNotifText,string cancelNotifText)
    {
        ReminderNotifText = reminderNotifText;
        CancelNotifText = cancelNotifText;
    }
    public string ReminderNotifText { get; set; }
    public string CancelNotifText { get; set; }
}
