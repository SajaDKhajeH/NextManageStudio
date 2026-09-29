namespace Studio.Application.Features.ShiftSchedules.Dtos;

public class WorkDayScheduleDto
{
    public int Day { get; set; }
    public string DayName { get; set; } = string.Empty;
    public int DayOfWeekIndex { get; set; }
    public bool IsOff { get; set; }
    public int ShiftCount { get; set; }
    public WorkShiftDto Shift1 { get; set; } = new();
    public WorkShiftDto Shift2 { get; set; } = new();
}
