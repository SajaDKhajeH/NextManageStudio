namespace Studio.Application.Features.Schedules.Queries.GetScheduleDepositState;

public class GetScheduleDepositStateDto
{
    public void SetTransaction(string date, string time, long amount, bool rulesAccepted)
    {
        Date = date;
        Time = time;
        IsPaid = true;
        Amount = amount;
        RulesAccepted = rulesAccepted;
    }
    public void SetSms(string date, string time, string smsCreatedBy, bool rulesAccepted)
    {
        Date = date;
        Time = time;
        IsSmsSent = true;
        SmsCreatedBy = smsCreatedBy;
        RulesAccepted = rulesAccepted;
    }

    public bool RulesAccepted { get; set; }

    public string Date { get; set; }
    public string Time { get; set; }

    public bool IsPaid { get; set; }
    public long Amount { get; set; }

    public bool IsSmsSent { get; set; }
    public string SmsCreatedBy { get; set; }

    public void SetNotifText(string reminderNotifText, string cancelNotifText)
    {
        ReminderNotifText = reminderNotifText;
        CancelNotifText = cancelNotifText;
    }
    public string ReminderNotifText { get; set; }
    public string CancelNotifText { get; set; }
}
