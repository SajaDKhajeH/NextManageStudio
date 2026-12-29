using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Tracks.Commands;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.MyDesk;

/// <summary>One work session of the person. Deliberately without money, phone numbers, co-workers and the project's own (free text) title.</summary>
public record MyDeskTimeDto(long Id, string Date, string Start, string End, int? Duration, string FamilyTitle, string ProjectTypes,
    string Location, string Hall, List<string> Roles);

/// <summary>An appointment booked in the shift's hall during the shift; the same privacy as <see cref="MyDeskTimeDto"/>.</summary>
public record MyDeskAppointmentDto(long Id, string Start, string End, string FamilyTitle, string ProjectType);

/// <param name="Appointments">Without cancelled ones and without the person's own sessions, which are in <c>Times</c>.</param>
public record MyDeskShiftDto(long Id, string Date, string Start, string End, string Location, string Hall, List<MyDeskAppointmentDto> Appointments);

public record MyDeskDayDto(string Date, bool IsToday);

/// <summary>A week from Saturday to Friday.</summary>
public record MyDeskWeekDto(string StudioName, string PreviousWeek, string NextWeek, List<MyDeskDayDto> Days, List<MyDeskTimeDto> Times,
    List<MyDeskShiftDto> Shifts);

/// <param name="From">Any Jalali day of the wanted week (yyyy/MM/dd); empty = the current week.</param>
public record GetMyDeskWeekQuery(string From = null) : IRequest<Result<MyDeskWeekDto>>;

public class GetMyDeskWeekQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser, ICurrentTenantService tenantService)
    : IRequestHandler<GetMyDeskWeekQuery, Result<MyDeskWeekDto>>
{
    /// <summary>The roles whose sessions the desk shows; hall shifts are shown for any role of the person.</summary>
    private static readonly byte[] DeskRoles = [(byte)Domain.Enums.Roles.Photographer, (byte)Domain.Enums.Roles.Videographer];

    public async Task<Result<MyDeskWeekDto>> Handle(GetMyDeskWeekQuery request, CancellationToken ct)
    {
        var today = MyDeskFollowups.Now().Date;
        var day = today;
        if (!string.IsNullOrWhiteSpace(request.From))
        {
            if (!TrackDetailValidationRules.IsValidShamsiDate(request.From))
                return Result<MyDeskWeekDto>.Invalid("تاریخ معتبر نیست");
            day = new PersianDate(request.From).MiladiDate!.Value.Date;
        }

        var saturday = SaturdayOf(day);
        var days = Enumerable.Range(0, 7).Select(i => saturday.AddDays(i)).ToList();
        var dates = days.Select(x => x.ToShamsi()).ToList();
        // ProjectTime.Date is text without a Gregorian column: also match old rows written without leading zeros.
        var stored = dates.Concat(dates.Select(x => string.Join('/', x.Split('/').Select(int.Parse)))).Distinct().ToList();
        var userId = currentUser.UserId;

        var times = await uow.ProjectTimes.AsNoTracking()
            .Where(t => stored.Contains(t.Date) && t.StaffsActive && !t.Project.Deleted && !t.Project.IsFailed
                        && (t.ScheduleId == null || !t.Schedule.IsCanceled)
                        && t.Staffs.Any(s => s.StaffUserRole.UserId == userId && DeskRoles.Contains(s.StaffUserRole.RoleId)))
            .Select(t => new
            {
                t.Id, t.Date, t.Time, t.Duration, t.ProjectId, t.ScheduleId, Location = t.Location.Title, Hall = t.Hall.Title,
                Family = t.Project.Family.Title,
                Roles = t.Staffs.Where(s => s.StaffUserRole.UserId == userId && DeskRoles.Contains(s.StaffUserRole.RoleId))
                    .Select(s => s.StaffUserRole.Role.Title).Distinct().ToList()
            }).ToListAsync(ct);
        var projectIds = times.Select(x => x.ProjectId).Distinct().ToList();
        var types = (await uow.ProjectProjectTypes.AsNoTracking().Where(x => projectIds.Contains(x.ProjectId))
                .Select(x => new { x.ProjectId, x.ProjectType.Title }).ToListAsync(ct))
            .ToLookup(x => x.ProjectId, x => x.Title);

        var firstDay = DateOnly.FromDateTime(saturday);
        var lastDay = firstDay.AddDays(6);
        var shifts = await uow.StudioWorkDays.AsNoTracking()
            .Where(d => !d.IsOff && d.MiladiDate >= firstDay && d.MiladiDate <= lastDay)
            .SelectMany(d => d.Shifts, (d, s) => new { d, s })
            .Where(x => x.s.Staffs.Any(p => p.StaffUserRole.UserId == userId))
            .Select(x => new { x.s.Id, x.d.HallId, x.d.MiladiDate, x.s.StartTime, x.s.EndTime, Hall = x.d.Hall.Title, Location = x.d.Hall.Parent.Title })
            .ToListAsync(ct);

        var halls = shifts.Select(x => (long?)x.HallId).Distinct().ToList();
        var afterFriday = saturday.AddDays(7);
        var appointments = await uow.Schedules.AsNoTracking()
            .Where(x => !x.IsCanceled && halls.Contains(x.HallId) && x.Time != null
                        && x.MiladiDate >= saturday && x.MiladiDate < afterFriday
                        && (x.ProjectId == null || (!x.Project.Deleted && !x.Project.IsFailed)))
            .Select(x => new { x.Id, x.HallId, x.MiladiDate, Start = x.Time.Value, x.Duration, x.ProjectId, Family = x.Family.Title, Type = x.PhotoTopic.Title })
            .ToListAsync(ct);
        // The person's own session of an appointment is already on the calendar; old sessions have no link to theirs.
        appointments.RemoveAll(a => times.Any(t => t.ScheduleId == a.Id
            || (t.ScheduleId == null && t.ProjectId == a.ProjectId && t.Time == a.Start && ExecutionRules.Normalize(t.Date) == a.MiladiDate.ToShamsi())));
        List<MyDeskAppointmentDto> During(long hallId, DateOnly date, TimeSpan start, TimeSpan end) => appointments
            .Where(x => x.HallId == hallId && DateOnly.FromDateTime(x.MiladiDate) == date && Overlaps(x.Start, x.Duration, start, end))
            .OrderBy(x => x.Start).ThenBy(x => x.Id)
            .Select(x => new MyDeskAppointmentDto(x.Id, Clock(x.Start), x.Duration > 0 ? Clock(x.Start + TimeSpan.FromMinutes(x.Duration)) : null,
                MyDeskText.WithoutNumbers(x.Family), MyDeskText.WithoutNumbers(x.Type)))
            .ToList();

        return Result<MyDeskWeekDto>.Ok(new MyDeskWeekDto(tenantService.CurrentTenant?.TenantName,
            saturday.AddDays(-7).ToShamsi(), saturday.AddDays(7).ToShamsi(),
            days.Select((x, i) => new MyDeskDayDto(dates[i], x == today)).ToList(),
            times.OrderBy(x => ExecutionRules.Normalize(x.Date), StringComparer.Ordinal).ThenBy(x => x.Time).ThenBy(x => x.Id)
                .Select(x => new MyDeskTimeDto(x.Id, ExecutionRules.Normalize(x.Date), Clock(x.Time),
                    x.Time != null && x.Duration > 0 ? Clock(x.Time.Value + TimeSpan.FromMinutes(x.Duration.Value)) : null,
                    x.Duration, MyDeskText.WithoutNumbers(x.Family), MyDeskText.WithoutNumbers(string.Join("، ", types[x.ProjectId])), x.Location, x.Hall, x.Roles)).ToList(),
            shifts.OrderBy(x => x.MiladiDate).ThenBy(x => x.StartTime).ThenBy(x => x.Id)
                .Select(x => new MyDeskShiftDto(x.Id, x.MiladiDate.ToDateTime(TimeOnly.MinValue).ToShamsi(),
                    Clock(x.StartTime), Clock(x.EndTime), x.Location, x.Hall,
                    During(x.HallId, x.MiladiDate, x.StartTime, x.EndTime))).ToList()));
    }

    /// <summary>The Iranian week starts on Saturday.</summary>
    public static DateTime SaturdayOf(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 1) % 7));

    /// <summary>Whether an appointment falls in a shift, also only partly.</summary>
    public static bool Overlaps(TimeSpan start, int minutes, TimeSpan shiftStart, TimeSpan shiftEnd)
        => start < shiftEnd && (start >= shiftStart || start + TimeSpan.FromMinutes(minutes) > shiftStart);

    // A session running past midnight ends at a clock time of the next day.
    private static string Clock(TimeSpan? time) => time?.ToString(@"hh\:mm");
}
