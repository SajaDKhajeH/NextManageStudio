using Studio.Application.Features.Alerts;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

/// <summary>Shifts, follow-up cases, alerts and the timeline.</summary>
public partial class GetPersonnelProfileSectionQueryHandler
{
    private sealed record FollowupCase(PersonnelRow Row, bool Owned, string NextDate, int OwnActions);

    private List<FollowupCase> _followups;

    private async Task<List<PersonnelRow>> ShiftsAsync(CancellationToken ct)
    {
        var id = _person.UserId;
        var shifts = await uow.StudioWorkDays.AsNoTracking()
            .SelectMany(d => d.Shifts, (d, s) => new { d, s })
            .Where(x => x.s.Staffs.Any(p => p.StaffUserRole.UserId == id))
            .Select(x => new
            {
                x.s.Id, x.d.Year, x.d.Month, x.d.Day, x.d.IsOff, Hall = x.d.Hall.Title, x.s.ShiftNumber, x.s.StartTime, x.s.EndTime,
                UserRoleIds = x.s.Staffs.Where(p => p.StaffUserRole.UserId == id).Select(p => p.StaffUserRoleId).ToList()
            })
            .ToListAsync(ct);

        var items = shifts.Select(s => new
        {
            Shift = s,
            Date = $"{s.Year:0000}/{s.Month:00}/{s.Day:00}",
            // A shift ending at or before its start runs past midnight.
            End = s.EndTime > s.StartTime ? s.EndTime : s.EndTime + TimeSpan.FromDays(1)
        }).ToList();
        var sameDay = items.Where(i => !i.Shift.IsOff).ToLookup(i => i.Date);

        var rows = items.Select(i =>
        {
            var s = i.Shift;
            var overlaps = !s.IsOff && sameDay[i.Date].Any(o => o.Shift.Id != s.Id && o.Shift.StartTime < i.End && s.StartTime < o.End);
            return (i.Date, s.StartTime, s.Id, Row: new PersonnelRow
            {
                Id = $"shift-{s.Id}",
                Title = $"شیفت {s.ShiftNumber}",
                RoleIds = s.UserRoleIds.Distinct().Select(r => $"legacy_{r}").ToList(),
                Date = i.Date,
                DateKey = i.Date,
                Branch = s.Hall,
                Start = Clock(s.StartTime),
                End = Clock(s.EndTime),
                Status = s.IsOff ? "cancelled" : "scheduled",
                StatusTitle = s.IsOff ? "تعطیلی سالن" : PersonnelProfileRules.StatusTitles["scheduled"],
                Detail = overlaps ? "هم‌زمانی با شیفت دیگری در همین روز" : null
            });
        }).ToList();

        // Today and coming days first (nearest on top), then the history newest first.
        return rows.Where(r => string.CompareOrdinal(r.Date, _today) >= 0)
            .OrderBy(r => r.Date, StringComparer.Ordinal).ThenBy(r => r.StartTime).ThenBy(r => r.Id)
            .Concat(rows.Where(r => string.CompareOrdinal(r.Date, _today) < 0)
                .OrderByDescending(r => r.Date, StringComparer.Ordinal).ThenByDescending(r => r.StartTime).ThenByDescending(r => r.Id))
            .Select(r => r.Row).ToList();
    }

    /// <summary>
    /// Cases the person owns now (the latest entry names them for the next step) and cases they acted on. Ownership of an
    /// earlier entry that someone else has since taken over does not count.
    /// </summary>
    private async Task<List<FollowupCase>> FollowupsAsync(CancellationToken ct)
    {
        if (_followups != null)
            return _followups;
        var id = _person.UserId;
        var tracks = await uow.Tracks.AsNoTracking()
            .Where(t => t.Details.Any(d => d.CreatedById == id || d.NextTrackById == id))
            .Select(t => new
            {
                t.Id, Family = t.Family.Title, Type = t.Type.Title, t.IsCaseClosed,
                Details = t.Details.Select(d => new
                {
                    d.Id, d.Date, d.Time, d.MiladiDate, d.NextDate, d.NextTime, d.NextTrackById, d.CreatedById, d.Desc
                }).ToList()
            })
            .ToListAsync(ct);

        var cases = new List<(string Sort, long Id, FollowupCase Case)>();
        foreach (var t in tracks)
        {
            var latest = t.Details.OrderByDescending(d => d.MiladiDate).ThenByDescending(d => d.Id).First();
            var own = t.Details.Where(d => d.CreatedById == id)
                .OrderByDescending(d => d.MiladiDate).ThenByDescending(d => d.Id).ToList();
            var owned = !t.IsCaseClosed && latest.NextTrackById == id;
            if (!owned && own.Count == 0)
                continue;

            var nextDate = !t.IsCaseClosed && !string.IsNullOrWhiteSpace(latest.NextDate) ? latest.NextDate : null;
            var status = t.IsCaseClosed ? "completed"
                : owned && nextDate != null && string.CompareOrdinal(nextDate, _today) < 0 ? "overdue" : "open";
            var last = own.FirstOrDefault() ?? latest;
            var row = new PersonnelRow
            {
                Id = $"track-{t.Id}",
                Title = t.Family,
                Type = t.Type,
                Date = Join(" ", last.Date, last.Time),
                DateKey = last.Date,
                Due = nextDate == null ? null : Join(" ", nextDate, latest.NextTime),
                Status = status,
                StatusTitle = t.IsCaseClosed ? "بسته‌شده"
                    : owned || status == "overdue" ? PersonnelProfileRules.StatusTitles[status] : "باز - مسئول دیگر",
                Detail = Join(" | ", $"اقدام‌های ثبت‌شده توسط این شخص: {own.Count}",
                    string.IsNullOrWhiteSpace(last.Desc) ? null : $"آخرین شرح: {last.Desc}"),
                Source = currentUser.Role is Roles.Admin or Roles.Secretary
                    ? new PersonnelSource("followup", t.Id.ToString(), true) : null
            };
            cases.Add((last.Date, t.Id, new FollowupCase(row, owned, nextDate, own.Count)));
        }

        return _followups = cases.OrderByDescending(c => c.Case.Owned)
            .ThenByDescending(c => c.Sort, StringComparer.Ordinal).ThenByDescending(c => c.Id)
            .Select(c => c.Case).ToList();
    }

    private async Task<PersonnelList> FollowupListAsync(PersonnelFilter filter, CancellationToken ct)
    {
        var cases = await FollowupsAsync(ct);
        List<PersonnelMetric> metrics =
        [
            new("پرونده‌های در مسئولیت", cases.Count(c => c.Owned), "باز و با مسئولیت فعلی"),
            new("پرونده‌های دارای اقدام", cases.Count(c => c.OwnActions > 0), "بدون تکرار"),
            new("اقدام‌های ثبت‌شده", cases.Sum(c => c.OwnActions), "همه‌ی زمان‌ها")
        ];
        return List("followups", cases.Select(c => c.Row).ToList(), filter, metrics);
    }

    /// <summary>Alerts whose owner is the person. Who may see alerts at all, and finance ones, follows the Alert Center.</summary>
    private async Task<List<PersonnelRow>> AlertRowsAsync(CancellationToken ct)
    {
        var items = await reader.GetOwnedAlertsAsync(_person.UserId, _alertViewer.CanSeeFinance, _alertViewer.OwnOnly, ct);
        return items.Select(a =>
        {
            var created = TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(a.CreatedAtUtc, DateTimeKind.Utc), AlertTime.Tehran);
            var status = a.Status == AlertStatus.Resolved ? "resolved" : "open";
            return new PersonnelRow
            {
                Id = $"alert-{a.Id}",
                Title = Join(" - ", a.Title, a.CustomerName),
                Date = created.ToShamsiWithTime(),
                DateKey = created.ToShamsi(),
                Status = status,
                StatusTitle = PersonnelProfileRules.StatusTitles[status],
                Detail = a.Detail,
                Source = new PersonnelSource("alert", a.Id.ToString(), true)
            };
        }).OrderBy(r => r.Status == "resolved").ToList();
    }

    private sealed record Event(DateTime At, long Id, PersonnelRow Row);

    /// <summary>
    /// What the person recorded: project changes, follow-up entries and bookings. It shows who recorded something, not who
    /// did the work. Each source is filtered and cut in SQL, so only the rows up to the requested page are read.
    /// </summary>
    private async Task<PersonnelList> TimelineAsync(PersonnelFilter filter, CancellationToken ct)
    {
        const string notice = "فعالیت‌هایی که این شخص در سامانه «ثبت کرده» است؛ الزاماً انجام‌دهنده‌ی کار نیست.";
        // Nothing here is attributed to a role.
        if (filter.RoleId != null)
            return new PersonnelList(_person.Id, "timeline", [], 0, [], notice);

        var id = _person.UserId;
        var from = filter.From == null ? (DateTime?)null : PersonnelProfileRules.Gregorian(filter.From);
        var before = filter.To == null ? (DateTime?)null : PersonnelProfileRules.Gregorian(filter.To).AddDays(1);
        var search = filter.Search;
        var take = filter.PageIndex * filter.PageSize;
        var coreStaff = CoreStaff;
        var events = new List<Event>();

        // Log texts can quote amounts and customer details: only core staff read them.
        var logQuery = uow.ProjectLogs.AsNoTracking().Where(l => l.CreatedById == id && l.IsSuccess);
        if (from != null) logQuery = logQuery.Where(l => l.CreationTime >= from);
        if (before != null) logQuery = logQuery.Where(l => l.CreationTime < before);
        if (search != null)
            logQuery = logQuery.Where(l => l.Project.Code.Contains(search) || (coreStaff && l.Text.Contains(search)));
        var total = await logQuery.CountAsync(ct);
        var logs = await logQuery.OrderByDescending(l => l.CreationTime).ThenByDescending(l => l.Id).Take(take)
            .Select(l => new { l.Id, l.CreationTime, l.ProjectId, l.Project.Code, l.LogType, l.Text })
            .ToListAsync(ct);
        events.AddRange(logs.Select(l => TimelineEvent(l.CreationTime, $"log-{l.Id}", l.Id,
            Join(" - ", ((Enum)l.LogType).GetDisplayName(), l.Code), coreStaff ? l.Text : null, ProjectSource(l.ProjectId))));

        if (_sections["followups"])
        {
            var trackQuery = uow.TrackDetails.AsNoTracking().Where(d => d.CreatedById == id);
            if (from != null) trackQuery = trackQuery.Where(d => d.MiladiDate >= from);
            if (before != null) trackQuery = trackQuery.Where(d => d.MiladiDate < before);
            if (search != null)
                trackQuery = trackQuery.Where(d => d.Track.Family.Title.Contains(search) || d.Desc.Contains(search));
            total += await trackQuery.CountAsync(ct);
            var entries = await trackQuery.OrderByDescending(d => d.MiladiDate).ThenByDescending(d => d.Id).Take(take)
                .Select(d => new { d.Id, d.MiladiDate, d.Desc, d.TrackId, Family = d.Track.Family.Title })
                .ToListAsync(ct);
            events.AddRange(entries.Select(d => TimelineEvent(d.MiladiDate, $"track-{d.Id}", d.Id,
                Join(" - ", "ثبت پیگیری", d.Family), d.Desc,
                coreStaff ? new PersonnelSource("followup", d.TrackId.ToString(), true) : null)));
        }

        var bookingQuery = uow.Schedules.AsNoTracking().Where(s => s.SchedulerId == id);
        if (from != null) bookingQuery = bookingQuery.Where(s => s.CreationTime >= from);
        if (before != null) bookingQuery = bookingQuery.Where(s => s.CreationTime < before);
        if (search != null)
            bookingQuery = bookingQuery.Where(s => s.Family.Title.Contains(search) || s.PhotoTopic.Title.Contains(search));
        total += await bookingQuery.CountAsync(ct);
        var bookings = await bookingQuery.OrderByDescending(s => s.CreationTime).ThenByDescending(s => s.Id).Take(take)
            .Select(s => new { s.Id, s.CreationTime, Family = s.Family.Title, Topic = s.PhotoTopic.Title, s.Date, s.Time, s.IsCanceled })
            .ToListAsync(ct);
        events.AddRange(bookings.Select(s => TimelineEvent(s.CreationTime, $"booking-{s.Id}", s.Id,
            Join(" - ", "ثبت نوبت", s.Topic, s.Family),
            Join(" | ", $"تاریخ نوبت: {Join(" ", s.Date, Clock(s.Time))}", s.IsCanceled ? "لغو شده" : null), null)));

        var page = events.OrderByDescending(e => e.At).ThenByDescending(e => e.Id)
            .Skip((filter.PageIndex - 1) * filter.PageSize).Take(filter.PageSize).Select(e => e.Row).ToList();
        return new PersonnelList(_person.Id, "timeline", page, total, [], notice);
    }

    private Event TimelineEvent(DateTime at, string key, long id, string title, string detail, PersonnelSource source)
        => new(at, id, new PersonnelRow
        {
            Id = key,
            Title = title,
            Date = at.ToShamsiWithTime(),
            Actor = _person.Name,
            StatusTitle = "ثبت‌شده",
            Detail = detail,
            Source = source
        });
}
