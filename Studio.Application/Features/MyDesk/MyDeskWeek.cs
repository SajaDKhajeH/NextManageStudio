using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Tracks.Commands;
using Studio.Domain.ValueObjects;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.MyDesk;

/// <summary>One work session of the person. Deliberately without money, phone numbers, co-workers and the project's own (free text) title.</summary>
public record MyDeskTimeDto(long Id, string Date, string Start, string End, int? Duration, string FamilyTitle, string ProjectTypes,
    string Location, string Hall, List<string> Roles);

public record MyDeskShiftDto(long Id, string Date, string Start, string End, string Location, string Hall);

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
                t.Id, t.Date, t.Time, t.Duration, t.ProjectId, Location = t.Location.Title, Hall = t.Hall.Title,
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
            .Select(x => new { x.s.Id, x.d.MiladiDate, x.s.StartTime, x.s.EndTime, Hall = x.d.Hall.Title, Location = x.d.Hall.Parent.Title })
            .ToListAsync(ct);

        return Result<MyDeskWeekDto>.Ok(new MyDeskWeekDto(tenantService.CurrentTenant?.TenantName,
            saturday.AddDays(-7).ToShamsi(), saturday.AddDays(7).ToShamsi(),
            days.Select((x, i) => new MyDeskDayDto(dates[i], x == today)).ToList(),
            times.OrderBy(x => ExecutionRules.Normalize(x.Date), StringComparer.Ordinal).ThenBy(x => x.Time).ThenBy(x => x.Id)
                .Select(x => new MyDeskTimeDto(x.Id, ExecutionRules.Normalize(x.Date), Clock(x.Time),
                    x.Time != null && x.Duration > 0 ? Clock(x.Time.Value + TimeSpan.FromMinutes(x.Duration.Value)) : null,
                    x.Duration, MyDeskText.WithoutNumbers(x.Family), MyDeskText.WithoutNumbers(string.Join("، ", types[x.ProjectId])), x.Location, x.Hall, x.Roles)).ToList(),
            shifts.OrderBy(x => x.MiladiDate).ThenBy(x => x.StartTime).ThenBy(x => x.Id)
                .Select(x => new MyDeskShiftDto(x.Id, x.MiladiDate.ToDateTime(TimeOnly.MinValue).ToShamsi(),
                    Clock(x.StartTime), Clock(x.EndTime), x.Location, x.Hall)).ToList()));
    }

    /// <summary>The Iranian week starts on Saturday.</summary>
    public static DateTime SaturdayOf(DateTime day) => day.Date.AddDays(-(((int)day.DayOfWeek + 1) % 7));

    // A session running past midnight ends at a clock time of the next day.
    private static string Clock(TimeSpan? time) => time?.ToString(@"hh\:mm");
}
