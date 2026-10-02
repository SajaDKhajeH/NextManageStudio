using Studio.Application.Features.ShiftSchedules.Dtos;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.ShiftSchedules.Commands;

public class SaveMonthScheduleCommand : IRequest<Result>
{
    public int Year { get; set; }
    public int Month { get; set; }
    public long HallId { get; set; }
    public List<WorkDayScheduleDto> ScheduleDays { get; set; } = [];
}

public class SaveMonthScheduleCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<SaveMonthScheduleCommand, Result>
{
    public async Task<Result> Handle(SaveMonthScheduleCommand req, CancellationToken ct)
    {
        var existingDays = await uow.StudioWorkDays
            .Include(d => d.Shifts)
                .ThenInclude(s => s.Staffs)
            .Where(d => d.Year == req.Year && d.Month == req.Month && d.HallId == req.HallId)
            .ToListAsync(ct);

        if (existingDays.Any())
        {
            uow.StudioWorkDays.RemoveRange(existingDays);
        }

        var newDays = req.ScheduleDays.Select(d =>
        {
            var persianDate = new PersianDate($"{req.Year}/{req.Month:00}/{d.Day:00}");
            var workDay = new StudioWorkDay
            {
                HallId = req.HallId,
                Year = req.Year,
                Month = (byte)req.Month,
                Day = (byte)d.Day,
                IsOff = d.IsOff,
                ShiftCount = (byte)d.ShiftCount,
                MiladiDate = persianDate.MiladiDateOnly,
                Shifts = []
            };

            if (!d.IsOff)
            {
                var s1 = new StudioWorkShift
                {
                    ShiftNumber = 1,
                    StartTime = TimeSpan.Parse(d.Shift1.StartTime),
                    EndTime = TimeSpan.Parse(d.Shift1.EndTime),
                    SlotDuration = d.Shift1.SlotDuration > 0 ? d.Shift1.SlotDuration : 60,
                    Staffs = d.Shift1.Staff.Select(st => new StudioWorkShiftStaff { StaffUserRoleId = st.Id }).ToList()
                };
                workDay.Shifts.Add(s1);

                if (d.ShiftCount == 2)
                {
                    var s2 = new StudioWorkShift
                    {
                        ShiftNumber = 2,
                        StartTime = TimeSpan.Parse(d.Shift2.StartTime),
                        EndTime = TimeSpan.Parse(d.Shift2.EndTime),
                        SlotDuration = d.Shift2.SlotDuration > 0 ? d.Shift2.SlotDuration : 60,
                        Staffs = d.Shift2.Staff.Select(st => new StudioWorkShiftStaff { StaffUserRoleId = st.Id }).ToList()
                    };
                    workDay.Shifts.Add(s2);
                }
            }

            return workDay;
        }).ToList();

        await uow.StudioWorkDays.AddRangeAsync(newDays, ct);
        var result = await uow.SaveChangesAsync(ct);

        return result;
    }
}