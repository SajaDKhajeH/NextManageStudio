using Studio.Application.Features.Alerts;
using Studio.Application.Features.Execution;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

using ProjectStatuses = Studio.Domain.Enums.ProjectStatuses;

/// <summary>Project times and production items of the person, and the open-task list built from them.</summary>
public partial class GetPersonnelProfileSectionQueryHandler
{
    private sealed record WorkTime(long Id, long ProjectId, string Date, TimeSpan? Time, string Location, string Hall,
        string Code, string Title, string Family, string Status, ProjectStatuses StepKey, bool IsFailed,
        string DesignerStep, string EditorStep, string AlbumStep, List<long> UserRoleIds);

    private sealed record WorkItem(string Kind, long Id, long ProjectTimeId, string Due, DateTime? DoneAtUtc);

    private List<WorkTime> _times;
    private List<WorkItem> _items;

    private bool Viewer(params Roles[] roles) => roles.Contains(currentUser.Role);
    private bool CoreStaff => Viewer(Roles.Admin, Roles.Secretary);

    private static string Clock(TimeSpan? time) => time?.ToString(@"hh\:mm");
    private static string Join(string separator, params string[] parts) => string.Join(separator, parts.Where(p => !string.IsNullOrWhiteSpace(p)));

    private async Task LoadWorkAsync(CancellationToken ct)
    {
        if (_times != null)
            return;
        var id = _person.UserId;

        var photos = await uow.ProjectPhotos.AsNoTracking().Where(x => x.DesignerId == id && x.ProjectTime.PhotosActive)
            .Select(x => new WorkItem("photo", x.Id, x.ProjectTimeId, x.DeliveryDate, x.DoneAtUtc)).ToListAsync(ct);
        var videos = await uow.ProjectVideos.AsNoTracking().Where(x => x.EditorId == id && x.ProjectTime.VideosActive)
            .Select(x => new WorkItem("video", x.Id, x.ProjectTimeId, x.DeliveryDate, x.DoneAtUtc)).ToListAsync(ct);
        var albums = await uow.ProjectAlbums.AsNoTracking().Where(x => x.DesignerId == id && x.ProjectTime.AlbumActive)
            .Select(x => new WorkItem("album", x.Id, x.ProjectTimeId, x.DeliveryDate, x.DoneAtUtc)).ToListAsync(ct);
        _items = photos.Concat(videos).Concat(albums).ToList();

        var itemTimes = _items.Select(x => x.ProjectTimeId).Distinct().ToList();
        _times = await uow.ProjectTimes.AsNoTracking()
            .Where(t => itemTimes.Contains(t.Id) || t.Staffs.Any(s => s.StaffUserRole.UserId == id))
            .Select(t => new WorkTime(t.Id, t.ProjectId, t.Date, t.Time, t.Location.Title, t.Hall.Title,
                t.Project.Code, t.Project.Title, t.Project.Family.Title, t.Project.Status.Title, t.Project.Status.StepKey,
                t.Project.IsFailed, t.Project.DesignerStep.Title, t.Project.EditorStep.Title, t.Project.AlbumDesignerStep.Title,
                t.Staffs.Where(s => s.StaffUserRole.UserId == id).Select(s => s.StaffUserRoleId).ToList()))
            .ToListAsync(ct);
    }

    private static bool Cancelled(WorkTime t) => t.IsFailed || t.StepKey == ProjectStatuses.FailedFinished;
    private static bool Finished(WorkTime t) => t.StepKey == ProjectStatuses.SuccessFinished;
    private static string ProjectLabel(WorkTime t) => Join(" - ", t.Code, t.Title, t.Family);

    /// <summary>The person's own role a production item belongs to: design for photo/album, editing for video.</summary>
    private List<string> ItemRoles(string kind)
    {
        var wanted = kind == "video" ? Roles.Editor : Roles.Designer;
        var role = _person.Roles.Where(r => (Roles)r.RoleId == wanted).OrderByDescending(r => r.Active).FirstOrDefault();
        return role == null ? [] : [role.Key];
    }

    private static List<string> TimeRoles(WorkTime t) => t.UserRoleIds.Distinct().Select(r => $"legacy_{r}").ToList();

    private PersonnelSource ProjectSource(long projectId)
        => CoreStaff ? new PersonnelSource("project", projectId.ToString(), true) : null;

    /// <summary>Core staff open the project; production staff open their own board.</summary>
    private PersonnelSource ItemSource(string kind, long projectId)
    {
        if (CoreStaff)
            return ProjectSource(projectId);
        var canOpen = Viewer(kind == "video" ? Roles.Editor : Roles.Designer);
        return canOpen ? new PersonnelSource(kind, projectId.ToString(), true) : null;
    }

    private static (string Label, Func<WorkTime, string> Stage, ProductionTransitionKind Transition) KindInfo(string kind) => kind switch
    {
        "photo" => ("عکس", t => t.DesignerStep, ProductionTransitionKind.PhotoStage),
        "video" => ("فیلم", t => t.EditorStep, ProductionTransitionKind.VideoStage),
        _ => ("آلبوم", t => t.AlbumStep, ProductionTransitionKind.AlbumStage)
    };

    private async Task<List<PersonnelRow>> ProductionRowsAsync(CancellationToken ct)
    {
        await LoadWorkAsync(ct);
        var times = _times.ToDictionary(t => t.Id);
        var projectIds = _items.Where(i => times.ContainsKey(i.ProjectTimeId)).Select(i => times[i.ProjectTimeId].ProjectId)
            .Distinct().ToList();
        var entries = await stages.GetStageEntriesAsync(projectIds, ct);

        var rows = new List<(int Group, string Due, long Id, PersonnelRow Row)>();
        foreach (var item in _items)
        {
            if (!times.TryGetValue(item.ProjectTimeId, out var t))
                continue;
            var (label, stageOf, transition) = KindInfo(item.Kind);
            var stage = stageOf(t);
            var status = PersonnelProfileRules.ProductionStatus(Cancelled(t), Finished(t) || item.DoneAtUtc != null, item.Due, stage, _today);
            // Only a recorded transition counts; older work has none and is never dated from something else.
            var entered = entries.TryGetValue((t.ProjectId, transition), out var at)
                ? TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(at, DateTimeKind.Utc), AlertTime.Tehran).ToShamsiWithTime()
                : null;
            var row = new PersonnelRow
            {
                Id = $"{item.Kind}-{item.Id}",
                Title = ProjectLabel(t),
                RoleIds = ItemRoles(item.Kind),
                Type = label,
                Stage = stage,
                Due = item.Due,
                DateKey = string.IsNullOrWhiteSpace(item.Due) ? null : item.Due,
                Status = status,
                StatusTitle = PersonnelProfileRules.StatusTitles[status],
                Branch = Join(" / ", t.Location, t.Hall),
                Detail = Join(" | ", $"تایم پروژه: {Join(" ", t.Date, Clock(t.Time))}", $"وضعیت پروژه: {t.Status}",
                    entered == null ? null : $"ورود به مرحله: {entered}",
                    item.DoneAtUtc == null ? null : $"انجام شد: {ExecutionRules.Moment(item.DoneAtUtc.Value)}"),
                Source = ItemSource(item.Kind, t.ProjectId)
            };
            var group = status is "completed" or "cancelled" ? 1 : 0;
            rows.Add((group, item.Due, item.Id, row));
        }

        // Open work first, nearest delivery date on top (undated last); then the history.
        return rows.OrderBy(r => r.Group)
            .ThenBy(r => string.IsNullOrWhiteSpace(r.Due))
            .ThenBy(r => r.Group == 0 ? r.Due : null, StringComparer.Ordinal)
            .ThenByDescending(r => r.Due, StringComparer.Ordinal)
            .ThenByDescending(r => r.Id)
            .Select(r => r.Row).ToList();
    }

    private async Task<List<PersonnelRow>> ProjectRowsAsync(CancellationToken ct)
    {
        await LoadWorkAsync(ct);
        var items = _items.ToLookup(i => i.ProjectTimeId);
        var rows = _times.Select(t =>
        {
            var status = Cancelled(t) ? "cancelled" : Finished(t) ? "completed"
                : string.CompareOrdinal(t.Date, _today) >= 0 ? "scheduled" : "inProgress";
            var row = new PersonnelRow
            {
                Id = $"time-{t.Id}",
                Title = ProjectLabel(t),
                RoleIds = TimeRoles(t).Concat(items[t.Id].SelectMany(i => ItemRoles(i.Kind))).Distinct().ToList(),
                Date = Join(" ", t.Date, Clock(t.Time)),
                DateKey = t.Date,
                Branch = Join(" / ", t.Location, t.Hall),
                Status = status,
                StatusTitle = t.Status,
                Source = ProjectSource(t.ProjectId)
            };
            return (t.Date, t.Time, t.Id, Row: row);
        });
        return rows.OrderByDescending(r => r.Date, StringComparer.Ordinal).ThenByDescending(r => r.Time).ThenByDescending(r => r.Id)
            .Select(r => r.Row).ToList();
    }

    /// <summary>
    /// Open work: today's and coming project times (they simply leave the list once their day has passed), production items
    /// until the project is finished or failed, and open follow-up cases the person currently owns.
    /// </summary>
    private async Task<List<PersonnelRow>> TasksAsync(CancellationToken ct)
    {
        await LoadWorkAsync(ct);
        var rows = _times
            .Where(t => t.UserRoleIds.Count > 0 && !Cancelled(t) && !Finished(t) && string.CompareOrdinal(t.Date, _today) >= 0)
            .Select(t => new PersonnelRow
            {
                Id = $"time-{t.Id}",
                Title = $"تایم پروژه {ProjectLabel(t)}",
                RoleIds = TimeRoles(t),
                Branch = Join(" / ", t.Location, t.Hall),
                Due = Join(" ", t.Date, Clock(t.Time)),
                DateKey = t.Date,
                Status = "pending",
                StatusTitle = PersonnelProfileRules.StatusTitles["pending"],
                Source = ProjectSource(t.ProjectId)
            })
            .ToList();

        rows.AddRange((await ProductionRowsAsync(ct))
            .Where(r => r.Status is not ("completed" or "cancelled"))
            .Select(r => new PersonnelRow
            {
                Id = r.Id,
                Title = $"آماده‌سازی {r.Type} {r.Title}",
                RoleIds = r.RoleIds,
                Branch = r.Branch,
                Due = r.Due,
                DateKey = r.DateKey,
                Status = r.Status,
                StatusTitle = r.StatusTitle,
                Detail = Join(" | ", r.Stage == null ? null : $"مرحله: {r.Stage}", r.Detail),
                Source = r.Source
            }));

        if (_sections["followups"])
            rows.AddRange((await FollowupsAsync(ct)).Where(f => f.Owned).Select(f => new PersonnelRow
            {
                Id = f.Row.Id,
                Title = $"پیگیری {f.Row.Title}",
                Due = f.Row.Due,
                DateKey = f.NextDate,
                Status = f.Row.Status == "overdue" ? "overdue" : "pending",
                StatusTitle = PersonnelProfileRules.StatusTitles[f.Row.Status == "overdue" ? "overdue" : "pending"],
                Detail = f.Row.Detail,
                Source = f.Row.Source
            }));

        return rows.OrderBy(r => r.DateKey == null).ThenBy(r => r.DateKey, StringComparer.Ordinal)
            .ThenBy(r => r.Due, StringComparer.Ordinal).ThenBy(r => r.Id, StringComparer.Ordinal).ToList();
    }
}
