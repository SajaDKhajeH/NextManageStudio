namespace Studio.Domain.Entities;

/// <summary>
/// A customer's booking from the website: first a temporary hold of one time (<see cref="BookingRequestStatus.Held"/>, kept
/// until <see cref="ExpiresUtc"/>), then the submitted request. While a hold is live the time counts as taken, for the website
/// and for the panel's own booking.
/// </summary>
public class BookingRequest : ITenantOwned
{
    public const int CodeLength = 10;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The random tracking code the customer sees; unique within the studio.</summary>
    public string PublicCode { get; set; }
    /// <summary>Chosen by the browser for one submit, so pressing the button twice creates one request.</summary>
    public Guid? ClientRequestId { get; set; }
    /// <summary>The mobile proven by the booking session.</summary>
    public string Mobile { get; set; }
    public BookingRequestStatus Status { get; set; }
    public long HallId { get; set; }
    /// <summary>The project type (<see cref="Item"/>).</summary>
    public long PhotoTopicId { get; set; }
    /// <summary>Persian date, as in <see cref="Schedule.Date"/>.</summary>
    public string Date { get; set; }
    public DateTime MiladiDate { get; set; }
    public TimeSpan Time { get; set; }
    public TimeSpan EndTime { get; set; }
    public DateTime CreatedUtc { get; set; }
    /// <summary>The hold lasts until then; a hold past it no longer takes the time, whether or not it was cleaned up.</summary>
    public DateTime ExpiresUtc { get; set; }
    public DateTime? SubmittedUtc { get; set; }
    /// <summary>The deposit asked at submit, fixed here: the studio may change its setting before staff review the receipt.</summary>
    public decimal DepositAmount { get; set; }
    public BookingPaymentMethod? PaymentMethod { get; set; }
    public long? DiscoveryMethodId { get; set; }
    /// <summary>What the customer entered (people, as typed), kept on the request. The family itself is never edited from it.</summary>
    public string PeopleJson { get; set; }
    public long? FamilyId { get; set; }
    /// <summary>The family was made by this request (not found by mobile): an abandoned payment removes it again.</summary>
    public bool FamilyCreated { get; set; }
    public long? ScheduleId { get; set; }
    /// <summary>The sample photo (<see cref="SiteMedia"/>) the customer marked «همین مدل را می‌خواهم»; <c>null</c> when none.</summary>
    public long? SampleMediaId { get; set; }
}

public enum BookingRequestStatus : byte
{
    /// <summary>The time is kept for the customer until it expires.</summary>
    Held = 1,
    /// <summary>The customer chose another time or left.</summary>
    Released = 2,
    /// <summary>Not submitted in time (marked by a cleanup; the expiry time already freed it).</summary>
    Expired = 3,
    /// <summary>Submitted, waiting for staff (a receipt to check).</summary>
    PendingReview = 4,
    /// <summary>Booked and confirmed.</summary>
    Confirmed = 5,
    /// <summary>The appointment is made and waits for the customer to pay at the gateway; <see cref="BookingRequest.ExpiresUtc"/> is the payment deadline.</summary>
    AwaitingPayment = 6,
    /// <summary>The customer paid but the time is no longer free (or the appointment was cancelled meanwhile): staff move it.</summary>
    NeedsReschedule = 7,
    /// <summary>Staff refused the receipt; the appointment is cancelled.</summary>
    Rejected = 8
}

public enum BookingPaymentMethod : byte
{
    None = 0,
    Receipt = 1,
    Gateway = 2
}
