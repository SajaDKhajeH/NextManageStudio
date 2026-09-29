namespace Studio.Application.Features.ShiftSchedules.Dtos;

public class WorkShiftDto
{
    public string StartTime { get; set; } = "09:00";
    public string EndTime { get; set; } = "14:00";
    public int SlotDuration { get; set; } = 60;
    public List<ShiftStaffDto> Staff { get; set; } = new();
}