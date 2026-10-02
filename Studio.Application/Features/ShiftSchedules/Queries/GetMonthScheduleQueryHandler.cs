using Studio.Application.Features.ShiftSchedules.Dtos;

namespace Studio.Application.Features.ShiftSchedules.Queries;

public record GetMonthScheduleQuery : IRequest<Result<List<WorkDayScheduleDto>>>
{
    public int Year { get; init; }
    public int Month { get; init; }
    public DateTime? MiladiDate { get; set; }
    public long HallId { get; init; }
}

public class GetMonthScheduleQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetMonthScheduleQuery, Result<List<WorkDayScheduleDto>>>
{
    public async Task<Result<List<WorkDayScheduleDto>>> Handle(
        GetMonthScheduleQuery req,
        CancellationToken ct)
    {
        var workDaysQuery = uow.StudioWorkDays
            .AsNoTracking()
            .Where(d => d.HallId == req.HallId)
            .Include(d => d.Shifts)
                .ThenInclude(s => s.Staffs)
                    .ThenInclude(sur => sur.StaffUserRole)
                        .ThenInclude(u => u.User)
            .Include(d => d.Shifts)
                .ThenInclude(s => s.Staffs)
                    .ThenInclude(sur => sur.StaffUserRole)
                        .ThenInclude(r => r.Role)
            .AsQueryable();
        if (req.MiladiDate.HasValue)
        {
            var dateOnly = DateOnly.FromDateTime(req.MiladiDate.Value);
            workDaysQuery = workDaysQuery.Where(d => d.MiladiDate == dateOnly);
        }
        else
        {
            workDaysQuery = workDaysQuery.Where(d => d.Year == req.Year && d.Month == req.Month);
        }

        var workDays = await workDaysQuery.ToListAsync(ct);

        var result = workDays.Select(d =>
        {
            var s1 = d.Shifts.FirstOrDefault(s => s.ShiftNumber == 1);
            var s2 = d.Shifts.FirstOrDefault(s => s.ShiftNumber == 2);

            return new WorkDayScheduleDto
            {
                Day = d.Day,
                IsOff = d.IsOff,
                ShiftCount = d.ShiftCount,
                Shift1 = s1 != null ? new WorkShiftDto
                {
                    StartTime = s1.StartTime.ToString(@"hh\:mm"),
                    EndTime = s1.EndTime.ToString(@"hh\:mm"),
                    SlotDuration = s1.SlotDuration,
                    Staff = s1.Staffs.Select(st => new ShiftStaffDto
                    {
                        Id = st.StaffUserRoleId,
                        Name = $"{st.StaffUserRole.User.FirstName} {st.StaffUserRole.User.LastName}",
                        RoleTitle = st.StaffUserRole.Role.Title
                    }).ToList()
                } : new WorkShiftDto(),
                Shift2 = s2 != null ? new WorkShiftDto
                {
                    StartTime = s2.StartTime.ToString(@"hh\:mm"),
                    EndTime = s2.EndTime.ToString(@"hh\:mm"),
                    SlotDuration = s2.SlotDuration,
                    Staff = s2.Staffs.Select(st => new ShiftStaffDto
                    {
                        Id = st.StaffUserRoleId,
                        Name = $"{st.StaffUserRole.User.FirstName} {st.StaffUserRole.User.LastName}",
                        RoleTitle = st.StaffUserRole.Role.Title
                    }).ToList()
                } : new WorkShiftDto()
            };
        }).OrderBy(x => x.Day).ToList();

        return Result<List<WorkDayScheduleDto>>.Ok(result);
    }
}