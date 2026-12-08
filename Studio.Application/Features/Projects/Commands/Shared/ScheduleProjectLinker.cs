using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Entities.ShiftSchedules;
using Studio.Domain.Enums;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.Shared;

/// <summary>Turns appointments into project times — used when appointments are grouped into or attached to a project.</summary>
public class ScheduleProjectLinker
{
    private readonly Dictionary<long, long> _locationByHall;
    private readonly List<StudioWorkDay> _workDays;

    private ScheduleProjectLinker(Dictionary<long, long> locationByHall, List<StudioWorkDay> workDays)
    {
        _locationByHall = locationByHall;
        _workDays = workDays;
    }

    /// <summary>Loads the location and the day's shifts of every hall the appointments use.</summary>
    public static async Task<ScheduleProjectLinker> LoadAsync(IStudioUnitOfWork uow, IReadOnlyCollection<Schedule> schedules, CancellationToken ct)
    {
        var hallIds = schedules.Where(x => x.HallId.HasValue).Select(x => x.HallId.Value).Distinct().ToList();
        var locations = await uow.Items
            .AsNoTracking()
            .Where(x => hallIds.Contains(x.Id) && x.ParentId != null)
            .Select(x => new { x.Id, LocationId = x.ParentId.Value })
            .ToDictionaryAsync(x => x.Id, x => x.LocationId, ct);

        var days = schedules.Select(x => DateOnly.FromDateTime(x.MiladiDate)).Distinct().ToList();
        var workDays = await uow.StudioWorkDays
            .AsNoTracking()
            .Include(x => x.Shifts)
                .ThenInclude(x => x.Staffs)
            .Where(x => hallIds.Contains(x.HallId) && days.Contains(x.MiladiDate))
            .ToListAsync(ct);

        return new ScheduleProjectLinker(locations, workDays);
    }

    /// <summary>False when the appointment has no hall, or its hall has no location (a project time needs both).</summary>
    public bool TryGetLocation(Schedule schedule, out long locationId)
    {
        locationId = 0;
        return schedule.HallId.HasValue && _locationByHall.TryGetValue(schedule.HallId.Value, out locationId);
    }

    /// <summary>A project time for the appointment, staffed by the shift that covers it (same rule as booking).</summary>
    public ProjectTime NewTime(Schedule schedule)
    {
        TryGetLocation(schedule, out var locationId);
        var time = new ProjectTime
        {
            Schedule = schedule,
            Date = schedule.Date,
            Time = schedule.Time,
            HallId = schedule.HallId.Value,
            LocationId = locationId,
            Duration = schedule.Duration > 0 ? schedule.Duration : null,
            StaffsActive = true,
            Staffs = new List<ProjectStaff>()
        };

        if (!schedule.Time.HasValue)
            return time;

        var start = schedule.Time.Value;
        var end = start.Add(TimeSpan.FromMinutes(schedule.Duration));
        var day = DateOnly.FromDateTime(schedule.MiladiDate);
        var shift = _workDays
            .Where(x => x.HallId == schedule.HallId && x.MiladiDate == day && !x.IsOff)
            .SelectMany(x => x.Shifts)
            .FirstOrDefault(x => start >= x.StartTime && end <= x.EndTime);

        foreach (var staff in shift?.Staffs ?? [])
            time.Staffs.Add(new ProjectStaff { StaffUserRoleId = staff.StaffUserRoleId, Fee = IranianMoney.Empty });

        return time;
    }

    /// <summary>Links the appointment and its deposit payments to the project. <c>Transactions</c> must be loaded.</summary>
    public static void Link(Schedule schedule, Project project)
    {
        schedule.Project = project;
        foreach (var deposit in schedule.Transactions.Where(x => x.PayRegard == PayRegards.ScheduleDeposit && x.ProjectId == null))
            deposit.Project = project;
    }
}
