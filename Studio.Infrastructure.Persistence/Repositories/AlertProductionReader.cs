using Microsoft.EntityFrameworkCore;
using Studio.Application.Common;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.Cheques;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Persistence.Repositories;

/// <summary>
/// The part of <see cref="AlertSourceReader"/> that reads delivery dates, execution teams, the «ready» step and cheques.
/// <list type="bullet">
/// <item><b>Open work</b> = a photo, film or album row (<see cref="ProjectWorks"/>) of a project that is neither finished nor failed,
/// not marked «انجام شد», and whose project does not stand in the last step of that board (the boards' own rule of finished).</item>
/// <item><b>Delivery day</b> = the Shamsi day of the row; a changed day is a new occurrence. An unreadable one counts as missing.</item>
/// <item><b>Step entry</b> = the latest <see cref="ProductionTransition"/> into the present step; projects without one entered it
/// before the history existed and are skipped, never dated by something else.</item>
/// </list>
/// </summary>
internal sealed class AlertProductionReader(StudioDbContext db, IStudioUnitOfWork uow)
{
    private sealed record Step(long Id, string Title);

    /// <summary>The steps of one board: a project without a step stands in the first; a board of one step has no end.</summary>
    private sealed record Board(List<Step> Steps)
    {
        public Step First => Steps.FirstOrDefault();
        public long LastId => Steps.Count > 1 ? Steps[^1].Id : 0;
        public Step Of(long? id) => id == null ? First : Steps.FirstOrDefault(x => x.Id == id) ?? new Step(id.Value, null);
    }

    private sealed class ProjectRow
    {
        public long Id { get; init; }
        public string Code { get; init; }
        public long FamilyId { get; init; }
        public string Family { get; init; }
        public long StatusId { get; init; }
        public DateTime CreationTime { get; init; }
        public long? PhotoStep { get; init; }
        public long? VideoStep { get; init; }
        public long? AlbumStep { get; init; }
        public List<long> Types { get; init; }

        public long? StepOf(ProjectWorkKind work) => work switch
        {
            ProjectWorkKind.Photo => PhotoStep,
            ProjectWorkKind.Video => VideoStep,
            _ => AlbumStep
        };
    }

    private sealed class TimeRow
    {
        public long Id { get; init; }
        public string Date { get; init; }
        public string Location { get; init; }
        /// <summary>«تایم باغ (1405/10/12)»</summary>
        public string Title => $"تایم {Location}".TrimEnd() + (string.IsNullOrWhiteSpace(Date) ? "" : $" ({Date.Trim()})");
    }

    private static readonly DateTime MinValidCreation = new(2000, 1, 1);

    private Dictionary<ProjectWorkKind, Board> _boards;

    /// <summary>The start of a Shamsi day in Tehran as UTC, with the day in its one spelling; null when it is not a date.</summary>
    private static (string Day, DateTime StartUtc)? Day(string shamsi)
        => ChequeRules.NormalizeDate(shamsi) is { } day ? (day, AlertTime.FromTehranWall(day.ToMiladi())) : null;

    private static string Plural(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => "عکس‌های",
        ProjectWorkKind.Video => "فیلم",
        _ => "آلبوم"
    };

    private static AlertCategory CategoryOf(ProjectWorkKind work) => work switch
    {
        ProjectWorkKind.Photo => AlertCategory.Photo,
        ProjectWorkKind.Video => AlertCategory.Video,
        _ => AlertCategory.Album
    };

    private async Task<Dictionary<ProjectWorkKind, Board>> BoardsAsync(CancellationToken ct)
    {
        if (_boards != null)
            return _boards;
        short[] categories = [(short)Categories.DesignerSteps, (short)Categories.EditorSteps, (short)Categories.AlbumSteps];
        var steps = await db.Set<Item>().AsNoTracking().Where(x => x.Active && categories.Contains(x.CategoryId))
            .OrderBy(x => x.Priority).Select(x => new { x.CategoryId, x.Id, x.Title }).ToListAsync(ct);
        return _boards = ProjectWorkKinds.All.ToDictionary(x => x, work =>
        {
            var category = (short)AlertCatalog.StageItemCategory(CategoryOf(work));
            return new Board(steps.Where(x => x.CategoryId == category).Select(x => new Step(x.Id, x.Title)).ToList());
        });
    }

    /// <summary>Projects that are still being worked on.</summary>
    private IQueryable<Project> Open() => db.Set<Project>().AsNoTracking()
        .Where(p => !p.IsFailed && p.Family != null
                    && p.Status.StepKey != ProjectStatuses.SuccessFinished && p.Status.StepKey != ProjectStatuses.FailedFinished);

    private static Task<List<ProjectRow>> RowsAsync(IQueryable<Project> projects, CancellationToken ct)
        => projects.Select(p => new ProjectRow
        {
            Id = p.Id, Code = p.Code, FamilyId = p.FamilyId, Family = p.Family.Title, StatusId = p.StatusId, CreationTime = p.CreationTime,
            PhotoStep = p.DesignerStepId, VideoStep = p.EditorStepId, AlbumStep = p.AlbumDesignerStepId,
            Types = p.ProjectProjectTypes.Select(t => t.ProjectTypeId).ToList()
        }).AsSplitQuery().ToListAsync(ct);

    /// <summary>photo/video/album × near, past.</summary>
    public async Task<Dictionary<string, List<AlertFact>>> DeliveriesAsync(HashSet<string> wanted, CancellationToken ct)
    {
        var data = new Dictionary<string, List<AlertFact>>();
        var boards = await BoardsAsync(ct);
        foreach (var work in ProjectWorkKinds.All)
        {
            var prefix = AlertCatalog.CategoryName(CategoryOf(work));
            var conditions = new[] { prefix + "_due", prefix + "_overdue" }.Where(wanted.Contains).ToList();
            if (conditions.Count == 0)
                continue;

            var open = Open();
            var works = ProjectWorks.All(uow, ProjectWorkKinds.Category(work))
                .Where(x => x.DoneAtUtc == null && x.DeliveryDate != null && x.DeliveryDate != "");
            var rows = await (from w in works
                              join p in open on w.ProjectId equals p.Id
                              join t in db.Set<ProjectTime>() on w.TimeId equals t.Id
                              select new
                              {
                                  w.Id, w.ProjectId, w.WorkerId, w.DeliveryDate, w.TimeId, t.Date, Location = t.Location.Title,
                                  Worker = db.Set<User>().Where(u => u.Id == w.WorkerId).Select(u => u.FirstName + " " + u.LastName).FirstOrDefault()
                              }).ToListAsync(ct);
            var projects = (await RowsAsync(open.Where(p => works.Any(w => w.ProjectId == p.Id)), ct)).ToDictionary(x => x.Id);
            var board = boards[work];

            var found = (from row in rows
                         where projects.ContainsKey(row.ProjectId)
                         let project = projects[row.ProjectId]
                         let step = board.Of(project.StepOf(work))
                         let day = Day(row.DeliveryDate)
                         where day != null && (step == null || step.Id != board.LastId)
                         select (row, project, step, Day: day.Value)).ToList();
            foreach (var condition in conditions)
                data[condition] = found.Select(x => new AlertFact
                {
                    Condition = condition, SourceKind = AlertSourceKind.Project, EntityId = x.project.Id, SourceId = x.row.Id,
                    Occurrence = x.Day.Day, // another delivery date counts anew
                    FamilyId = x.project.FamilyId, Customer = x.project.Family, OwnerId = x.row.WorkerId, OwnerName = x.row.Worker?.Trim(),
                    StatusId = x.project.StatusId, StageId = x.step?.Id, ProjectTypeIds = x.project.Types,
                    ReferenceUtc = x.Day.StartUtc, DayLabel = "تحویل",
                    Context = $"{Plural(work)} {new TimeRow { Date = x.row.Date, Location = x.row.Location }.Title}، پروژه {x.project.Code}، تاریخ تحویل {x.Day.Day}"
                }).ToList();
        }
        return data;
    }

    /// <summary>One alert per project time, naming what has no delivery date yet.</summary>
    public async Task<Dictionary<string, List<AlertFact>>> NoDeliveryDateAsync(CancellationToken ct)
    {
        var boards = await BoardsAsync(ct);
        var open = Open().Where(p => p.CreationTime > MinValidCreation);
        var times = (await (from t in db.Set<ProjectTime>().AsNoTracking()
                            join p in open on t.ProjectId equals p.Id
                            where t.PhotosActive || t.VideosActive || t.AlbumActive
                            select new { t.Id, t.ProjectId, t.Date, Location = t.Location.Title, t.PhotosActive, t.VideosActive, t.AlbumActive })
            .ToListAsync(ct));
        var projects = (await RowsAsync(open.Where(p => p.ProjectTimes.Any(t => t.PhotosActive || t.VideosActive || t.AlbumActive)), ct))
            .ToDictionary(x => x.Id);

        var missing = new Dictionary<long, List<ProjectWorkKind>>();
        foreach (var work in ProjectWorkKinds.All)
        {
            var works = (await ProjectWorks.All(uow, ProjectWorkKinds.Category(work)).Where(w => open.Any(p => p.Id == w.ProjectId))
                .Select(w => new { w.TimeId, w.DeliveryDate, w.DoneAtUtc }).ToListAsync(ct)).ToLookup(x => x.TimeId);
            foreach (var time in times.Where(t => work switch
                     {
                         ProjectWorkKind.Photo => t.PhotosActive,
                         ProjectWorkKind.Video => t.VideosActive,
                         _ => t.AlbumActive
                     }))
            {
                if (!projects.TryGetValue(time.ProjectId, out var project) || boards[work].Of(project.StepOf(work))?.Id == boards[work].LastId)
                    continue;
                var rows = works[time.Id].ToList();
                // A section that is on without a row has no date either.
                if (rows.Count > 0 && rows.All(r => r.DoneAtUtc != null || Day(r.DeliveryDate) != null))
                    continue;
                if (!missing.TryGetValue(time.Id, out var kinds))
                    missing[time.Id] = kinds = [];
                kinds.Add(work);
            }
        }

        return new Dictionary<string, List<AlertFact>>
        {
            ["project_no_due"] = times.Where(t => missing.ContainsKey(t.Id)).Select(t =>
            {
                var project = projects[t.ProjectId];
                return new AlertFact
                {
                    Condition = "project_no_due", SourceKind = AlertSourceKind.Project, EntityId = project.Id, SourceId = t.Id,
                    FamilyId = project.FamilyId, Customer = project.Family, StatusId = project.StatusId, ProjectTypeIds = project.Types,
                    ReferenceUtc = AlertTime.FromServerLocal(project.CreationTime),
                    Context = $"تاریخ تحویل {string.Join(" و ", missing[t.Id].Select(ProjectWorkKinds.Title))} برای {new TimeRow { Date = t.Date, Location = t.Location }.Title} ثبت نشده است، پروژه {project.Code}"
                };
            }).ToList()
        };
    }

    /// <summary>Times ahead (today included) whose team section is on and nobody is named. One person is enough.</summary>
    public async Task<Dictionary<string, List<AlertFact>>> TeamsAsync(DateTime nowUtc, CancellationToken ct)
    {
        var today = AlertTime.ToTehran(nowUtc).ToShamsi();
        var ahead = db.Set<ProjectTime>().AsNoTracking()
            .Where(t => t.StaffsActive && !t.Staffs.Any() && string.Compare(t.Date, today) >= 0);
        var open = Open();
        var times = await (from t in ahead
                           join p in open on t.ProjectId equals p.Id
                           select new { t.Id, t.ProjectId, t.Date, t.Time, Location = t.Location.Title }).ToListAsync(ct);
        var projects = (await RowsAsync(open.Where(p => ahead.Any(t => t.ProjectId == p.Id)), ct)).ToDictionary(x => x.Id);
        return new Dictionary<string, List<AlertFact>>
        {
            ["project_no_team"] = (from t in times
                                   where projects.ContainsKey(t.ProjectId)
                                   let project = projects[t.ProjectId]
                                   let day = Day(t.Date)
                                   where day != null
                                   select new AlertFact
                                   {
                                       Condition = "project_no_team", SourceKind = AlertSourceKind.Project, EntityId = project.Id, SourceId = t.Id,
                                       Occurrence = day.Value.Day, FamilyId = project.FamilyId, Customer = project.Family,
                                       StatusId = project.StatusId, ProjectTypeIds = project.Types, ReferenceUtc = day.Value.StartUtc, DayLabel = "تایم",
                                       Context = $"برای {new TimeRow { Date = t.Date, Location = t.Location }.Title}"
                                                 + (t.Time is { } at ? $" ساعت {at:hh\\:mm}" : "") + $" کسی در تیم اجرایی نیست، پروژه {project.Code}"
                                   }).ToList()
        };
    }

    /// <summary>One fact per project and board; the rule picks the steps that mean «ready».</summary>
    public async Task<Dictionary<string, List<AlertFact>>> ReadyStepsAsync(CancellationToken ct)
    {
        var boards = await BoardsAsync(ct);
        var projects = await RowsAsync(Open(), ct);
        var kinds = ProjectWorkKinds.All.Select(ProjectWorkKinds.Board).ToList();
        var open = Open();
        var entries = (await db.Set<ProductionTransition>().AsNoTracking()
                .Where(t => kinds.Contains(t.Kind) && t.ToId != null && open.Any(p => p.Id == t.ProjectId))
                .GroupBy(t => new { t.ProjectId, t.Kind, t.ToId })
                .Select(g => new { g.Key.ProjectId, g.Key.Kind, StepId = g.Key.ToId.Value, At = g.Max(t => t.EnteredAtUtc) }).ToListAsync(ct))
            .ToDictionary(x => (x.ProjectId, x.Kind, x.StepId), x => x.At);

        var facts = new List<AlertFact>();
        foreach (var project in projects)
            foreach (var work in ProjectWorkKinds.All)
            {
                if (project.StepOf(work) is not { } stepId || !entries.TryGetValue((project.Id, ProjectWorkKinds.Board(work), stepId), out var at))
                    continue;
                facts.Add(new AlertFact
                {
                    Condition = "project_ready_step", SourceKind = AlertSourceKind.Project, EntityId = project.Id, SourceId = project.Id,
                    Occurrence = $"{stepId}:{at.Ticks}", FamilyId = project.FamilyId, Customer = project.Family,
                    StatusId = project.StatusId, StageId = stepId, ProjectTypeIds = project.Types, ReferenceUtc = DateTime.SpecifyKind(at, DateTimeKind.Utc),
                    Context = $"{ProjectWorkKinds.Title(work)} پروژه {project.Code} در مرحلهٔ «{boards[work].Of(stepId).Title}» مانده و هنوز تحویل نشده است"
                });
            }
        return new Dictionary<string, List<AlertFact>> { ["project_ready_step"] = facts };
    }

    public async Task<Dictionary<string, List<AlertFact>>> ChequesAsync(HashSet<string> wanted, CancellationToken ct)
    {
        var rows = await db.Set<Cheque>().AsNoTracking()
            .Where(c => c.Status == ChequeStatuses.Pending || c.Status == ChequeStatuses.Bounced)
            .Select(c => new { c.Id, c.FamilyId, Family = c.Family.Title, c.Amount, c.CheckNumber, c.BankName, c.DueDate, c.Status, c.Version }).ToListAsync(ct);

        var data = new Dictionary<string, List<AlertFact>>();
        foreach (var condition in wanted)
        {
            var bounced = condition == "finance_cheque_bounced";
            data[condition] = (from c in rows
                               where c.Status == (bounced ? ChequeStatuses.Bounced : ChequeStatuses.Pending)
                               let day = Day(c.DueDate)
                               where bounced || day != null
                               select new AlertFact
                               {
                                   Condition = condition, SourceKind = AlertSourceKind.Cheque, EntityId = c.Id, SourceId = c.Id,
                                   Occurrence = bounced ? "0" : day.Value.Day, FamilyId = c.FamilyId, Customer = c.Family, Amount = c.Amount,
                                   ReferenceUtc = day?.StartUtc, DayLabel = "سررسید",
                                   Context = $"چک شماره {c.CheckNumber}" + (string.IsNullOrWhiteSpace(c.BankName) ? "" : $" بانک {c.BankName}") + $"، سررسید {c.DueDate}"
                               }).ToList();
        }
        return data;
    }
}
