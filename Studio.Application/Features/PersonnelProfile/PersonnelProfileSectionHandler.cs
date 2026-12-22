using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerProfile;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

/// <summary>
/// One section of the profile. Read-only: nothing is written, queued or sent. The data of a section is one person's, so
/// rows are projected flat (no per-row queries) and filtered/paged in memory; only the timeline, which grows without
/// bound, is filtered and cut in SQL.
/// </summary>
public partial class GetPersonnelProfileSectionQueryHandler(
    IStudioUnitOfWork uow, ICurrentUserService currentUser, IPersonnelProfileAccess access, IAlertAccess alerts,
    IPersonnelProfileReader reader, ICustomerProfileReader stages)
    : IRequestHandler<GetPersonnelProfileSectionQuery, Result<object>>
{
    private PersonnelTarget _person;
    private AlertViewer _alertViewer;
    private Dictionary<string, bool> _sections;
    private DateTime _now;
    private string _today;

    public async Task<Result<object>> Handle(GetPersonnelProfileSectionQuery request, CancellationToken ct)
    {
        var resolved = await access.ResolveAsync(request.Id, ct);
        if (!resolved.Success)
            return resolved.Failed<object>();
        _person = resolved.Data;

        if (!PersonnelProfileRules.Sections.Contains(request.Section))
            return Result<object>.Invalid("بخش درخواستی معتبر نیست");

        _alertViewer = await alerts.GetViewerAsync(ct);
        _sections = PersonnelProfileRules.AllowedSections(currentUser.Role, _alertViewer != null);
        if (!_sections[request.Section])
            return Result<object>.Forbidden("این بخش برای شما فعال نیست");

        var (filter, error) = PersonnelProfileRules.Validate(request.Section, request.RoleId, request.Status, request.Q,
            request.From, request.To, request.PageIndex, request.PageSize);
        if (error != null)
            return Result<object>.Invalid(error);

        _now = TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, AlertTime.Tehran);
        _today = _now.ToShamsi();

        return Result<object>.Ok(request.Section switch
        {
            "overview" => await OverviewAsync(filter, ct),
            "personal" => Personal(),
            "tasks" => List("tasks", await TasksAsync(ct), filter),
            "shifts" => List("shifts", await ShiftsAsync(ct), filter,
                notice: "برنامه‌ی کاریِ ثبت‌شده در تقویم شیفت است، نه حضور واقعی."),
            "projects" => List("projects", await ProjectRowsAsync(ct), filter),
            "production" => List("production", await ProductionRowsAsync(ct), filter,
                notice: "مرحله‌ی آماده‌سازی برای کل پروژه ثبت می‌شود، نه برای هر مورد."),
            "followups" => await FollowupListAsync(filter, ct),
            "alerts" => List("alerts", await AlertRowsAsync(ct), filter),
            _ => await TimelineAsync(filter, ct)
        });
    }

    private PersonnelList List(string section, List<PersonnelRow> rows, PersonnelFilter filter,
        List<PersonnelMetric> metrics = null, string notice = null)
    {
        var filtered = PersonnelProfileRules.Filter(rows, filter);
        return new PersonnelList(_person.Id, section,
            PersonnelProfileRules.Page(filtered, filter.PageIndex, filter.PageSize), filtered.Count, metrics ?? [], notice);
    }

    private PersonnelInfo Personal()
    {
        (string Label, string Value)[] items =
        [
            ("نام و نام خانوادگی", _person.Name),
            ("موبایل", _person.Mobile),
            ("تلفن", _person.Phone),
            ("تاریخ تولد", _person.BirthDate),
            ("نشانی", _person.Address),
            ("وضعیت حساب", _person.Active ? "فعال" : "غیرفعال"),
            ("نقش‌ها", string.Join("، ", _person.Roles.Where(r => r.Active).Select(r => r.Title)))
        ];
        return new PersonnelInfo(_person.Id,
            items.Where(i => !string.IsNullOrWhiteSpace(i.Value)).Select(i => new PersonnelField(i.Label, i.Value)).ToList(), []);
    }

    private async Task<PersonnelOverview> OverviewAsync(PersonnelFilter filter, CancellationToken ct)
    {
        var allTasks = await TasksAsync(ct);
        var shifts = await ShiftsAsync(ct);
        // The overview is scoped by the role filter only; it has no date range or search.
        var roleOnly = filter with { Status = null, Search = null, From = null, To = null };
        var tasks = PersonnelProfileRules.Filter(allTasks, roleOnly);

        var metrics = new List<PersonnelMetric>
        {
            new("کارهای امروز", tasks.Count(t => t.DateKey == _today), "موعد امروز"),
            new("عقب‌افتاده", tasks.Count(t => t.Status == "overdue"), "از موعد گذشته", "danger"),
            new("در حال انجام", tasks.Count(t => t.Status == "inProgress"), "دارای مرحله‌ی آماده‌سازی"),
            new("همه‌ی کارهای باز", tasks.Count, "بدون محدودیت تاریخ")
        };
        if (_sections["followups"] && filter.RoleId == null)
            metrics.Add(new("پیگیری‌های باز", tasks.Count(t => t.Source?.Kind == "followup"), "مسئول فعلی"));
        if (_sections["alerts"] && filter.RoleId == null)
            metrics.Add(new("هشدارهای باز", (await AlertRowsAsync(ct)).Count(a => a.Status == "open"), "مالک هشدار"));

        var todayShifts = PersonnelProfileRules.Filter(shifts, roleOnly)
            .Where(s => s.DateKey == _today && s.Status != "cancelled")
            .Select(s => new PersonnelShiftCard(s.Title, s.Branch, s.Start, s.End))
            .ToList();

        return new PersonnelOverview(_person.Id)
        {
            Metrics = metrics,
            TodayShifts = todayShifts,
            NextTasks = tasks.Take(5).ToList(),
            PeriodLabel = _today,
            ShiftMessage = todayShifts.Count > 0 ? null
                : shifts.Count > 0 ? "برای امروز شیفتی ثبت نشده است."
                : "در تقویم شیفت، برنامه‌ای برای این شخص ثبت نشده است.",
            Notices = ["«انجام‌دهنده‌ی واقعی» کار ثبت نمی‌شود؛ آمار عملکرد نمایش داده نمی‌شود."]
        };
    }
}
