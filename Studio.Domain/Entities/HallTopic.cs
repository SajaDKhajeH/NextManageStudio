namespace Studio.Domain.Entities;

/// <summary>
/// A project type a hall takes bookings for on the website, with the hall's appointment length. The form path is the type's (<see cref="SiteTopic.Pattern"/>), never the hall's. A hall without a row for a
/// type is not offered for it.
/// </summary>
public class HallTopic : ITenantOwned
{
    public const int MinSlotMinutes = 10;
    public const int MaxSlotMinutes = 480;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>The hall (<see cref="Item"/> of category Hall).</summary>
    public long HallId { get; set; }
    public long SiteTopicId { get; set; }
    public SiteTopic SiteTopic { get; set; }
    public bool Active { get; set; } = true;
    /// <summary>Appointment length in minutes; <c>null</c> = the length of the hall's shift.</summary>
    public int? SlotMinutes { get; set; }
}
