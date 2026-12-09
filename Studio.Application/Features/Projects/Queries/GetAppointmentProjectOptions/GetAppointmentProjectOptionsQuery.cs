namespace Studio.Application.Features.Projects.Queries.GetAppointmentProjectOptions;

/// <summary>
/// Dashboard "register project" for one appointment: the customer's projects of the appointment's day, so it can be
/// added to one of them instead of creating a second project. Property names are the page's JSON keys.
/// </summary>
public record GetAppointmentProjectOptionsQuery(long ScheduleId) : IRequest<Result<AppointmentProjectOptionsDto>>;

public class AppointmentProjectOptionsDto
{
    public long ScheduleId { get; set; }
    public long FamilyId { get; set; }
    public string Date { get; set; }
    /// <summary>The project the appointment already belongs to; 0 = none.</summary>
    public long LinkedProjectId { get; set; }
    public List<AppointmentProjectOptionDto> Projects { get; set; } = [];
}

public class AppointmentProjectOptionDto
{
    public long Id { get; set; }
    public string Code { get; set; }
    public string Title { get; set; }
    public string TypeTitle { get; set; }
    public string StatusTitle { get; set; }
    public List<AppointmentProjectTimeDto> Times { get; set; }
}

public class AppointmentProjectTimeDto
{
    public string Time { get; set; }
    public string LocationTitle { get; set; }
    public string HallTitle { get; set; }
}

public class GetAppointmentProjectOptionsQueryHandler(IStudioUnitOfWork uow, IProjectAccessService projectAccess)
    : IRequestHandler<GetAppointmentProjectOptionsQuery, Result<AppointmentProjectOptionsDto>>
{
    public async Task<Result<AppointmentProjectOptionsDto>> Handle(GetAppointmentProjectOptionsQuery request, CancellationToken ct)
    {
        var schedule = await uow.Schedules
            .AsNoTracking()
            .Where(x => x.Id == request.ScheduleId)
            .Select(x => new { x.Id, x.FamilyId, x.Date, x.ProjectId, x.IsCanceled })
            .SingleOrDefaultAsync(ct);
        if (schedule == null)
            return Result<AppointmentProjectOptionsDto>.NotFound("نوبت انتخاب‌شده یافت نشد!");
        if (schedule.IsCanceled)
            return Result<AppointmentProjectOptionsDto>.Invalid("نوبت انتخاب‌شده لغو شده است");

        var result = new AppointmentProjectOptionsDto
        {
            ScheduleId = schedule.Id,
            FamilyId = schedule.FamilyId,
            Date = schedule.Date?.Trim(),
            LinkedProjectId = schedule.ProjectId ?? 0
        };
        if (schedule.ProjectId.HasValue)
            return Result<AppointmentProjectOptionsDto>.Ok(result);

        var denied = await projectAccess.DeniedProjectTypeIdsAsync(ct);
        // A project "of that day": one of its times is on the date, or another appointment of that date belongs to it
        // (older project times may store the date unpadded).
        var projects = await uow.Projects
            .AsNoTracking()
            .WhereAccessible(denied)
            .Where(p => p.FamilyId == schedule.FamilyId && !p.IsFailed
                && (p.ProjectTimes.Any(t => t.Date == schedule.Date) || p.Schedules.Any(s => s.Date == schedule.Date && !s.IsCanceled)))
            .OrderByDescending(p => p.Id)
            .Select(p => new
            {
                p.Id,
                p.Code,
                p.Title,
                StatusTitle = p.Status.Title,
                Types = p.ProjectProjectTypes.Select(t => t.ProjectType.Title).ToList(),
                Times = p.ProjectTimes
                    .OrderBy(t => t.Date).ThenBy(t => t.Time)
                    .Select(t => new { t.Date, t.Time, LocationTitle = t.Location.Title, HallTitle = t.Hall.Title })
                    .ToList()
            })
            .ToListAsync(ct);

        result.Projects = projects.Select(p => new AppointmentProjectOptionDto
        {
            Id = p.Id,
            Code = p.Code,
            Title = p.Title,
            TypeTitle = string.Join("، ", p.Types),
            StatusTitle = p.StatusTitle,
            Times = p.Times.Select(t => new AppointmentProjectTimeDto
            {
                Time = $"{t.Date} {t.Time?.ToString(@"hh\:mm")}".Trim(),
                LocationTitle = t.LocationTitle,
                HallTitle = t.HallTitle
            }).ToList()
        }).ToList();

        return Result<AppointmentProjectOptionsDto>.Ok(result);
    }
}
