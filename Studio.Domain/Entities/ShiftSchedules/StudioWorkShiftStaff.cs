namespace Studio.Domain.Entities.ShiftSchedules;

public class StudioWorkShiftStaff : ITenantOwned
{
    public long Id { get; set; }
    /// <summary>DOM-01: backfilled from the shift.</summary>
    public int TenantId { get; set; }
    public long StudioWorkShiftId { get; set; }
    public StudioWorkShift StudioWorkShift { get; set; } = null!;
    public long StaffUserRoleId { get; set; }
    public UserRole StaffUserRole { get; set; }
}