namespace Studio.Domain.Entities.ShiftSchedules;

public class StudioWorkShiftStaff
{
    public long Id { get; set; }
    public long StudioWorkShiftId { get; set; }
    public StudioWorkShift StudioWorkShift { get; set; } = null!;
    public long StaffUserRoleId { get; set; }
    public UserRole StaffUserRole { get; set; }
}