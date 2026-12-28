namespace Studio.Shared.Constants;

public static class SettingKeys
{
    public const string CustomerFastRegisterPriority = "CustomerFastRegisterPriority";
    public const string DefaultDepositAmount = "DefaultDepositAmount";
    public const string IsToman = "IsToman";
    public const string PriceUnit = "PriceUnit";
    public const string TaxPercent = "TaxPercent";
    public const string StudioName = "StudioName";
    public const string MinimumPaymentPercentageReadyToDesign = "MinimumPaymentPercentageReadyToDesign";
    public const string KavenegarApiKey = "KavenegarApiKey";
    public const string KavenegarSender = "KavenegarSender";
    public const string MerchentCode = "MerchentCode";

    public const string FTPHost = "FTPHost";
    public const string FTPUsername = "FTPUsername";
    public const string FTPPassword = "FTPPassword";
    public const string FTPUrl = "FTPUrl";
    public const string FTPCapacity = "FTPCapacity";

    public const string Novin_CorporationPin = "Novin_CorporationPin";
    public const string Novin_TerminalId = "Novin_TerminalId";

    public const string PaymentGatewayName = "PaymentGatewayName";

    public const string UiConfig = "ui_config";

    public const string WorkStartTime = "WorkStartTime";
    public const string WorkEndTime = "WorkEndTime";
    public const string SlotIntervalMinutes = "SlotIntervalMinutes";

    // Settings.aspx (studio settings page). Missing rows keep the legacy behaviour — see StudioSettingsStore.
    /// <summary>"1"/"0". Missing: tax is on when <see cref="TaxPercent"/> &gt; 0 (legacy meaning).</summary>
    public const string InvoiceTaxEnabled = "InvoiceTaxEnabled";
    /// <summary>"online" | "inPerson" — tab opened first in the payment modal.</summary>
    public const string DefaultPaymentTab = "DefaultPaymentTab";
    // Payment modal profiles (schedule deposit / debt). A missing tab follows DefaultPaymentTab; a missing id = choose manually.
    public const string DepositDefaultPaymentTab = "DepositDefaultPaymentTab";
    public const string DepositDefaultPayTypeId = "DepositDefaultPayTypeId";
    public const string DepositDefaultCashBankId = "DepositDefaultCashBankId";
    public const string DebtDefaultPaymentTab = "DebtDefaultPaymentTab";
    public const string DebtDefaultPayTypeId = "DebtDefaultPayTypeId";
    public const string DebtDefaultCashBankId = "DebtDefaultCashBankId";
    /// <summary>"1": the payment modal's deposit link opens with its reminder switched on.</summary>
    public const string DepositReminderEnabled = "DepositReminderEnabled";
    /// <summary>Hours before the appointment suggested for the deposit reminder SMS.</summary>
    public const string DepositReminderHoursBefore = "DepositReminderHoursBefore";
    /// <summary>Hours before the appointment suggested as the payment deadline (auto-cancel).</summary>
    public const string DepositCancelHoursBefore = "DepositCancelHoursBefore";
    /// <summary>Minutes preselected in the new-appointment modal; "0" = none.</summary>
    public const string DefaultScheduleDurationMinutes = "DefaultScheduleDurationMinutes";
    /// <summary>"1": every appointment booked by staff requires a deposit (enforced by CreateSchedule).</summary>
    public const string RequireDepositToBook = "RequireDepositToBook";
    /// <summary>"1"/"0": the loyalty club (باشگاه مشتریان) is switched on for the tenant. Missing = off.</summary>
    public const string LoyaltyClubEnabled = "LoyaltyClubEnabled";
    /// <summary>Booking-method item preselected in the new-appointment modal; missing = none.</summary>
    public const string DefaultBookingMethodId = "DefaultBookingMethodId";
    /// <summary>"1": the appointment modal shows the minimum photo count field. Missing = hidden.</summary>
    public const string ShowMinimumPhotoCount = "ShowMinimumPhotoCount";
    /// <summary>Comma separated role ids: column order of the team in a project time. Missing = default order.</summary>
    public const string ProjectTeamRoleOrder = "ProjectTeamRoleOrder";
    /// <summary>Comma separated section names hidden in project times. Missing = all shown.</summary>
    public const string ProjectHiddenTimeSections = "ProjectHiddenTimeSections";
    /// <summary>"1": date, time, location, hall and duration of a project time linked to an appointment cannot be edited. Missing = off.</summary>
    public const string LockScheduleLinkedTimeFields = "LockScheduleLinkedTimeFields";

    /// <summary>"1": execution responsibilities (reservation, reception, …) are on. Missing = off.</summary>
    public const string ExecutionTeamEnabled = "ExecutionTeamEnabled";
    /// <summary>Column order of the combined team: <c>l7,e101</c> (l = staff role id, e = execution role id).</summary>
    public const string ExecutionTeamOrder = "ExecutionTeamOrder";

    // Requests from the studio's website (POST api/site/leads).
    /// <summary>Tracking case type they get. Written at the first request, by id because staff may rename the type.</summary>
    public const string WebsiteLeadTrackTypeId = "WebsiteLeadTrackTypeId";
    /// <summary>Staff member in charge of them. Missing = the first active secretary, otherwise the first active admin.</summary>
    public const string WebsiteLeadAssigneeUserId = "WebsiteLeadAssigneeUserId";

    /// <summary>"1": GettingStarted.aspx no longer opens by itself after sign-in, although the first setup is incomplete.</summary>
    public const string OnboardingAutoOpenStopped = "OnboardingAutoOpenStopped";

    public class JsonKeys
    {
        public class FastRegister
        {
            public const string Child = "child";
            public const string Father = "father";
            public const string Mother = "mother";
        }
    }
}
