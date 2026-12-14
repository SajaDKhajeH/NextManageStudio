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

    /// <summary>Settings.aspx switch, on only when both suggested moments below exist.</summary>
    public bool ReminderOnByDefault { get; set; }
    public string SuggestedRemindDate { get; set; }
    public string SuggestedRemindTime { get; set; }
    public string SuggestedExpireDate { get; set; }
    public string SuggestedExpireTime { get; set; }

    public void SetReminderSuggestion(bool enabled, (string Date, string Time)? remind, (string Date, string Time)? expire)
    {
        SuggestedRemindDate = remind?.Date;
        SuggestedRemindTime = remind?.Time;
        SuggestedExpireDate = expire?.Date;
        SuggestedExpireTime = expire?.Time;
        ReminderOnByDefault = enabled && remind != null && expire != null;
    }
}
