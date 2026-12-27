namespace Studio.Domain.Entities;

/// <summary>
/// The online booking website settings of one studio (one row per studio). The website address is not stored here: it is
/// <c>Tenant.BookingUrl</c>. Later phases add appearance, payment and SMS settings to this row.
/// </summary>
public class SiteProfile : ITenantOwned
{
    public const int DefaultHoldMinutes = 20;
    public const int DefaultMinLeadMinutes = 60;
    public const int DefaultOtpDailySmsCap = 200;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The studio switched its website on. Needs the platform feature too (<c>TenantFeature</c>).</summary>
    public bool Enabled { get; set; }
    /// <summary>
    /// The «وب‌سایت» item of the booking methods (<see cref="Item"/>, category BookingMethod): every site booking gets it,
    /// so reports can tell them apart. Kept by id because staff may rename the item.
    /// </summary>
    public long? WebsiteBookingMethodId { get; set; }
    public Item WebsiteBookingMethod { get; set; }
    /// <summary>What a customer does at the payment step. Anything but <see cref="SitePaymentMode.NoPayment"/> needs the matching setup (checked on save).</summary>
    public SitePaymentMode PaymentMode { get; set; }
    /// <summary>The deposit a customer pays for a booking, in the studio's own currency unit (rial or toman, as its settings say), the same for every project type. Only read when <see cref="PaymentMode"/> asks for a payment.</summary>
    public decimal DepositAmount { get; set; }
    /// <summary>How long a chosen time is kept for the customer while they enter details and pay.</summary>
    public int HoldMinutes { get; set; } = DefaultHoldMinutes;
    /// <summary>A time starting sooner than this from now is not offered.</summary>
    public int MinLeadMinutes { get; set; } = DefaultMinLeadMinutes;
    /// <summary>Most verification SMS the website may send for this studio in a day (the studio pays for them).</summary>
    public int OtpDailySmsCap { get; set; } = DefaultOtpDailySmsCap;
    /// <summary>
    /// Texts of the website's own SMS. <c>null</c> = the default text, empty = that message is switched off. Placeholders are
    /// replaced when the message is staged (see <c>SiteSmsCatalog</c>).
    /// </summary>
    public string SmsReceiptReceivedText { get; set; }
    public string SmsBookedText { get; set; }
    public string SmsNewRequestText { get; set; }
    public string SmsRejectedText { get; set; }
    /// <summary>Mobiles (comma or line separated) that get «new request»; empty = nobody is told.</summary>
    public string StaffSmsNumbers { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
}

public enum SitePaymentMode : byte
{
    /// <summary>The booking is confirmed at once; no deposit is asked.</summary>
    NoPayment = 0,
    /// <summary>The online payment gateway of the studio.</summary>
    Gateway = 1,
    /// <summary>A bank transfer with an uploaded receipt, checked by staff.</summary>
    Receipt = 2,
    /// <summary>The customer chooses between the two.</summary>
    Both = 3
}
