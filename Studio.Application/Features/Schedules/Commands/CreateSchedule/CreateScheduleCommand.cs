using System.Text.Json.Serialization;

namespace Studio.Application.Features.Schedules.Commands.CreateSchedule;

public class CreateScheduleCommand : IRequest<Result<long>>
{
    public string Date { get; set; }
    public string Time { get; set; }
    public int Duration { get; set; }
    public string Desc { get; set; }
    public long FamilyId { get; set; }
    public long? LocationId { get; set; }
    public long? HallId { get; set; }
    public long? PhotoTopicId { get; set; }
    public long? ProjectId { get; set; }
    public bool RequiredGetDeposit { get; set; }

    // The appointment modal leaves these two out when it does not show them (or could not load them), so the update must
    // tell "not sent" (keep the stored value) from an explicit null (clear it).
    private long? _bookingMethodId;
    private int? _minimumPhotoCount;
    private long? _reservationPersonnelId;

    /// <summary>Actual reservation performer; not the signed-in creator. Not sent = keep, null = unknown.</summary>
    public long? ReservationPersonnelId
    {
        get => _reservationPersonnelId;
        set { _reservationPersonnelId = value; ReservationPersonnelSpecified = true; }
    }

    [JsonIgnore]
    public bool ReservationPersonnelSpecified { get; private set; }

    public long? BookingMethodId
    {
        get => _bookingMethodId;
        set { _bookingMethodId = value; BookingMethodSpecified = true; }
    }

    public int? MinimumPhotoCount
    {
        get => _minimumPhotoCount;
        set { _minimumPhotoCount = value; MinimumPhotoCountSpecified = true; }
    }

    [JsonIgnore]
    public bool BookingMethodSpecified { get; private set; }

    [JsonIgnore]
    public bool MinimumPhotoCountSpecified { get; private set; }
}
