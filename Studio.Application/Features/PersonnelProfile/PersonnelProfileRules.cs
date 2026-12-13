using System.Globalization;
using Studio.Application.Features.CustomerBalances;
using Studio.Application.Features.CustomerProfile;
using Studio.Domain.Enums;

namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

/// <summary>Pure rules of the profile (no EF, no clock): who may see whom, sections, statuses, filtering and paging.</summary>
public static class PersonnelProfileRules
{
    public const int MaxPageSize = 20;
    public const int MaxSearchLength = 100;
    public const int MaxPageIndex = 500;
    public const string NotFoundMessage = "پرونده پرسنل در دسترس نیست";
    public const string ForbiddenMessage = "مجوز مشاهده این پرونده را ندارید";

    /// <summary>Every section of the page. The ones without a data source (completed, performance, finance, feedback,
    /// attendance) are never granted.</summary>
    public static readonly string[] Sections =
    [
        "overview", "tasks", "completed", "shifts", "projects", "production", "followups", "performance", "finance",
        "feedback", "attendance", "alerts", "personal", "timeline"
    ];

    public static Dictionary<string, bool> AllowedSections(Roles viewerRole, bool alerts)
        => Sections.ToDictionary(s => s, s => s switch
        {
            "overview" or "tasks" or "shifts" or "projects" or "production" or "personal" or "timeline" => true,
            "followups" => SeesTracking(viewerRole),
            "alerts" => alerts,
            _ => false
        });

    /// <summary>The roles that may read follow-up cases (same set as <c>TrackController</c>).</summary>
    public static bool SeesTracking(Roles role) => role is Roles.Admin or Roles.Secretary
        or Roles.Designer or Roles.DesignSupervisor or Roles.Editor or Roles.EditorSupervisor;

    /// <summary>Own profile: always. Another person's: Admin always, a Secretary unless the person is an Admin.</summary>
    public static bool CanViewPerson(Roles viewerRole, bool isSelf, bool targetIsAdmin)
        => isSelf || viewerRole == Roles.Admin || (viewerRole == Roles.Secretary && !targetIsAdmin);

    /// <summary>Status codes the page offers per section; anything else is rejected.</summary>
    public static readonly IReadOnlyDictionary<string, string[]> StatusFilters = new Dictionary<string, string[]>
    {
        ["tasks"] = ["pending", "inProgress", "overdue"],
        ["projects"] = ["scheduled", "inProgress", "completed", "cancelled"],
        ["production"] = ["pending", "inProgress", "overdue", "completed"],
        ["followups"] = ["open", "overdue", "completed"],
        ["alerts"] = ["open", "resolved"]
    };

    public static readonly IReadOnlyDictionary<string, string> StatusTitles = new Dictionary<string, string>
    {
        ["pending"] = "در انتظار انجام",
        ["inProgress"] = "در حال انجام",
        ["overdue"] = "عقب‌افتاده",
        ["completed"] = "تکمیل‌شده",
        ["cancelled"] = "لغوشده",
        ["scheduled"] = "برنامه‌ریزی‌شده",
        ["open"] = "باز",
        ["resolved"] = "رفع‌شده"
    };

    /// <summary>State of a production item of a project: the project decides when it is over, the delivery date when it is late.</summary>
    public static string ProductionStatus(bool cancelled, bool finished, string due, string stage, string today)
        => cancelled ? "cancelled"
            : finished ? "completed"
            : !string.IsNullOrWhiteSpace(due) && string.CompareOrdinal(due, today) < 0 ? "overdue"
            : !string.IsNullOrWhiteSpace(stage) ? "inProgress" : "pending";

    /// <summary>Normalizes the request filters. A null error means they are valid.</summary>
    public static (PersonnelFilter Filter, string Error) Validate(string section, string roleId, string status, string q,
        string from, string to, int pageIndex, int pageSize)
    {
        if (pageIndex < 1 || pageIndex > MaxPageIndex || pageSize < 1 || pageSize > MaxPageSize)
            return (null, "صفحه‌بندی نامعتبر است");
        if (q?.Length > MaxSearchLength)
            return (null, "متن جستجو بیش از حد طولانی است");
        if (!string.IsNullOrEmpty(status)
            && !(StatusFilters.TryGetValue(section, out var allowed) && allowed.Contains(status)))
            return (null, "وضعیت انتخاب‌شده معتبر نیست");

        string Bound(string value, out bool ok)
        {
            ok = true;
            if (CustomerBalanceRules.NormalizeText(value) == null)
                return null;
            if (CustomerProfileRules.ParseJalali(value) is { } d)
                return CustomerProfileRules.Jalali(d.Year, d.Month, d.Day);
            ok = false;
            return null;
        }

        var fromKey = Bound(from, out var fromOk);
        var toKey = Bound(to, out var toOk);
        if (!fromOk || !toOk || fromKey != null && toKey != null && string.CompareOrdinal(fromKey, toKey) > 0)
            return (null, "بازه‌ی تاریخ معتبر نیست");

        return (new PersonnelFilter(string.IsNullOrEmpty(roleId) ? null : roleId, string.IsNullOrEmpty(status) ? null : status,
            CustomerBalanceRules.NormalizeText(q), fromKey, toKey, pageIndex, pageSize), null);
    }

    /// <summary>Filters rows. A role filter keeps only rows really attributed to that role.</summary>
    public static List<PersonnelRow> Filter(IEnumerable<PersonnelRow> rows, PersonnelFilter f)
    {
        bool Matches(string value)
            => CustomerBalanceRules.NormalizeText(value)?.Contains(f.Search, StringComparison.OrdinalIgnoreCase) == true;

        return rows.Where(r =>
            (f.RoleId == null || r.RoleIds.Contains(f.RoleId))
            && (f.Status == null || r.Status == f.Status)
            && (f.From == null || r.DateKey != null && string.CompareOrdinal(r.DateKey, f.From) >= 0)
            && (f.To == null || r.DateKey != null && string.CompareOrdinal(r.DateKey, f.To) <= 0)
            && (f.Search == null || Matches(r.Title) || Matches(r.Type) || Matches(r.Stage) || Matches(r.Branch)
                || Matches(r.Detail))).ToList();
    }

    public static List<PersonnelRow> Page(IReadOnlyList<PersonnelRow> rows, int pageIndex, int pageSize)
        => rows.Skip((int)Math.Min((long)(pageIndex - 1) * pageSize, rows.Count)).Take(pageSize).ToList();

    /// <summary>Gregorian day of a valid Jalali <c>yyyy/MM/dd</c>.</summary>
    public static DateTime Gregorian(string jalali)
    {
        var d = CustomerProfileRules.ParseJalali(jalali)!.Value;
        return new PersianCalendar().ToDateTime(d.Year, d.Month, d.Day, 0, 0, 0, 0);
    }
}

public sealed record PersonnelFilter(string RoleId, string Status, string Search, string From, string To, int PageIndex, int PageSize);
