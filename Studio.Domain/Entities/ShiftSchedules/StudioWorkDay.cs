namespace Studio.Domain.Entities.ShiftSchedules;

public class StudioWorkDay : BaseTenantEntity
{
    public long HallId { get; set; }
    public Item Hall { get; set; }
    public int Year { get; set; }
    public byte Month { get; set; }
    public byte Day { get; set; }
    public DateOnly MiladiDate { get; set; }
    public bool IsOff { get; set; }
    public byte ShiftCount { get; set; } = 2;

    public ICollection<StudioWorkShift> Shifts { get; set; } = new List<StudioWorkShift>();
}