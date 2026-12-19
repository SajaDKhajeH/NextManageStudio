namespace Studio.Domain.Entities;

/// <summary>
/// The online booking website settings of one studio (one row per studio). The website address is not stored here: it is
/// <c>Tenant.WebsiteUrl</c>. Later phases add appearance, payment and SMS settings to this row.
/// </summary>
public class SiteProfile : ITenantOwned
{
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
