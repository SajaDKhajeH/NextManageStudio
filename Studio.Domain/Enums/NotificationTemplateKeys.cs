using Studio.Domain.NotifyHelper;

namespace Studio.Domain.Enums;

public static class NotificationTemplateKeys
{

    public static class Mahgard
    {
        //IMPORTATNT: if change these keys should change in [base].[usp_FamilyChild_LunarCalendar] too
        public const string _1 = "Mahgard_1";
        public const string _2 = "Mahgard_2";
        public const string _3 = "Mahgard_3";
        public const string _4 = "Mahgard_4";
        public const string _5 = "Mahgard_5";
        public const string _6 = "Mahgard_6";
        public const string _7 = "Mahgard_7";
        public const string _8 = "Mahgard_8";
        public const string _9 = "Mahgard_9";
        public const string _10 = "Mahgard_10";
        public const string _11 = "Mahgard_11";
        public const string Year = "Mahgard_Year";
        public static string[] All
        {
            get
            {
                return new string[]
                {
                    _1,_2, _3, _4, _5, _6, _7,_8,_9,_10,_11
                    ,Year
                };
            }
        }
    }
    public const string FatherBirthDate = "FatherBirthDate";
    public const string MotherBirthDate = "MotherBirthDate";
    /// <summary>Yearly, on the family's wedding date (<c>Family.MarriageDate</c>).</summary>
    public const string WeddingAnniversary = "WeddingAnniversary";
    public const string PayUrlKey = PayUrl.SchedulePayUrlKey;
    public const string ScheduleReminder = NotifyHelper.ScheduleReminder.ScheduleReminderKey;
    public const string AfterReservSchedule = ScheduleNotify.AfterReservScheduleKey;
    public const string InvoiceUrl = "InvoiceUrl";
    public const string ProjectBeneficiaryCreateProject = ProjectBeneficiaries.ProjectBeneficiaryCreateProjectKey;
    public const string ProjectBeneficiaryReminder = ProjectBeneficiaries.ProjectBeneficiaryReminderKey;
    public const string DepositPaymentReminder = ScheduleNotify.DepositPaymentReminderKey;
    public const string DepositPaymentExpired = ScheduleNotify.DepositPaymentExpiredKey;

}
