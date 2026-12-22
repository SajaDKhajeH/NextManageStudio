using Studio.Application.Dtos;
using System.Text.Json.Serialization;

namespace Studio.Application.Features.Settings.StudioSettings;

/// <summary>Contract of Settings.aspx (<c>assets/js/studio-settings.js</c>) — property names are the page's JSON keys.</summary>
public class StudioSettingsDto
{
    public FinancialSettingsDto Financial { get; set; } = new();
    public AppointmentSettingsDto Appointment { get; set; } = new();
    public CustomerRegistrationSettingsDto CustomerRegistration { get; set; } = new();
    /// <summary>Loyalty club on/off (Settings.aspx). Always sent on read; <c>null</c> on save = leave unchanged.</summary>
    public bool? LoyaltyClubEnabled { get; set; }
    /// <summary>Survey module switch — alias of <c>SurveySetting.Enabled</c>. Always sent on read; <c>null</c> on save = leave unchanged.</summary>
    public bool? SurveyEnabled { get; set; }
    /// <summary>Always sent on read; <c>null</c> on save = leave unchanged.</summary>
    public ProjectRegistrationSettingsDto ProjectRegistration { get; set; }
}

public class ProjectRegistrationSettingsDto
{
    /// <summary>Role ids, first = first column. Empty = default order; <c>null</c> on save = leave unchanged.</summary>
    public List<long> TeamRoleOrder { get; set; }
    /// <summary>Which sections a project time shows. <c>null</c> on save = leave unchanged.</summary>
    public VisibleTimeSectionsDto VisibleTimeSections { get; set; }
    /// <summary>Lock date/time/location/hall/duration of appointment-linked project times. Always sent on read; <c>null</c> on save = leave unchanged.</summary>
    public bool? LockScheduleLinkedTimeFields { get; set; }
    /// <summary>Execution responsibilities on/off. Always sent on read; <c>null</c> on save = leave unchanged.</summary>
    public bool? ExecutionTeamEnabled { get; set; }
    /// <summary>Typed keys <c>legacy:{roleId}</c> / <c>execution:{id}</c>. Empty = default; <c>null</c> on save = leave unchanged.</summary>
    public List<string> ExecutionTeamOrder { get; set; }
}

/// <summary>Display preference only: a hidden section keeps its data and its active switch.</summary>
public class VisibleTimeSectionsDto
{
    public bool Team { get; set; } = true;
    public bool Photo { get; set; } = true;
    public bool Video { get; set; } = true;
    public bool Album { get; set; } = true;
    public bool Equipment { get; set; } = true;
}

public class FinancialSettingsDto
{
    /// <summary>Deposit suggested when the payment modal opens for a customer without debt; <c>null</c> = not set.</summary>
    public long? DepositWhenNoDebtAmount { get; set; }
    public bool InvoiceTaxEnabled { get; set; }
    /// <summary>Whole percent 0–100 (invoices store the tax percent as a byte).</summary>
    public decimal InvoiceTaxRatePercent { get; set; }
    /// <summary><c>online</c> | <c>inPerson</c>.</summary>
    public string DefaultPaymentTab { get; set; }
    /// <summary>Payment modal opened for a schedule deposit. <c>null</c> on save = leave unchanged.</summary>
    public PaymentDefaultsDto DepositPaymentDefaults { get; set; }
    /// <summary>Payment modal opened for a debt / invoice. <c>null</c> on save = leave unchanged.</summary>
    public PaymentDefaultsDto DebtPaymentDefaults { get; set; }
    /// <summary>Reminder / auto-cancel of deposit payment links. <c>null</c> on save = leave unchanged.</summary>
    public DepositReminderDefaultsDto DepositReminderDefaults { get; set; }
}

/// <summary>What the payment modal suggests for a deposit link; staff can change it for each link.</summary>
public class DepositReminderDefaultsDto
{
    public const int DefaultCancelHours = 12;
    public const int MaxHours = 720;

    public bool ReminderEnabled { get; set; }
    public int ReminderHoursBefore { get; set; }
    public int CancelHoursBefore { get; set; }
}

/// <summary>What one kind of payment modal preselects. The ids are <c>Item</c> ids; <c>null</c> = choose manually.</summary>
public class PaymentDefaultsDto
{
    /// <summary><c>online</c> | <c>inPerson</c>.</summary>
    public string DefaultPaymentTab { get; set; }
    public long? PayTypeId { get; set; }
    public long? CashBankId { get; set; }
}

public class AppointmentSettingsDto
{
    /// <summary>One of <see cref="StudioSettingsStore.AllowedDurations"/>; 0 = no preselection.</summary>
    public int DefaultDurationMinutes { get; set; }
    public bool RequireDepositToBook { get; set; }
    /// <summary>Always sent on read; <c>null</c> on save = leave unchanged.</summary>
    public bool? ShowMinimumPhotoCount { get; set; }

    private long? _defaultBookingMethodId;
    /// <summary>Booking-method item id; <c>null</c> = no default. Left unchanged when the save does not contain it.</summary>
    public long? DefaultBookingMethodId
    {
        get => _defaultBookingMethodId;
        set { _defaultBookingMethodId = value; DefaultBookingMethodSpecified = true; }
    }

    [JsonIgnore]
    public bool DefaultBookingMethodSpecified { get; private set; }
}

public class CustomerRegistrationSettingsDto
{
    /// <summary>Permutation of <c>child</c>, <c>mother</c>, <c>father</c>; the first one opens expanded.</summary>
    public List<string> SectionOrder { get; set; } = new();
}

/// <summary>Settings plus an opaque version used for optimistic concurrency on save.</summary>
public class StudioSettingsEnvelope
{
    public StudioSettingsDto Settings { get; set; }
    public string Version { get; set; }
    /// <summary>Active booking methods, the choices of <see cref="AppointmentSettingsDto.DefaultBookingMethodId"/>.</summary>
    public List<ItemComboBoxDto> BookingMethods { get; set; }
    /// <summary>Every column <see cref="ProjectRegistrationSettingsDto.ExecutionTeamOrder"/> can hold, inactive roles included.</summary>
    public List<Execution.ExecutionOrderItem> ExecutionTeamOrderItems { get; set; }
    /// <summary>Keys of the optional modules the platform made available to this tenant.</summary>
    public List<string> Features { get; set; }
}

/// <summary>What the staff modals (payment / appointment) need when they open — readable by every staff role.</summary>
public class FormDefaultsDto
{
    public long? DepositWhenNoDebtAmount { get; set; }
    public string DefaultPaymentTab { get; set; }
    public PaymentDefaultsDto DepositPaymentDefaults { get; set; }
    public PaymentDefaultsDto DebtPaymentDefaults { get; set; }
    public int DefaultDurationMinutes { get; set; }
    public bool RequireDepositToBook { get; set; }
    public long? DefaultBookingMethodId { get; set; }
    public List<ItemComboBoxDto> BookingMethods { get; set; }
    public bool ShowMinimumPhotoCount { get; set; }
    public List<long> TeamRoleOrder { get; set; }
    public VisibleTimeSectionsDto VisibleTimeSections { get; set; }
    /// <summary>Explicit boolean for the project form; the server enforces the lock independently of the client.</summary>
    public bool LockScheduleLinkedTimeFields { get; set; }
    /// <summary>Execution responsibilities capability of the current user.</summary>
    public Execution.ExecutionCapability ExecutionTeamV1 { get; set; }
}
