namespace Studio.Domain.Entities.ShiftSchedules;

public class StudioWorkShift
{
    public long Id { get; set; }
    public long StudioWorkDayId { get; set; }
    public StudioWorkDay StudioWorkDay { get; set; } = null!;
    public byte ShiftNumber { get; set; }
    public TimeSpan StartTime { get; set; }
    public TimeSpan EndTime { get; set; }
    public int SlotDuration { get; set; }

    public ICollection<StudioWorkShiftStaff> Staffs { get; set; } = new List<StudioWorkShiftStaff>();
}