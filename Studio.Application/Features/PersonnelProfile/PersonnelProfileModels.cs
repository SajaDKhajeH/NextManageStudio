namespace Studio.Application.Features.PersonnelProfile;

using Roles = Studio.Domain.Enums.Roles;

// Wire contract of PersonnelProfile.aspx (new-feature/Mahya_PersonnelProfile_V1_Claude_EN.md). Property names are fixed by the page.
// A person is a system user, so personnelId is the user id (sent as a string, the page treats it as opaque).

public record PersonnelRole(string Id, string Title, bool Active);

public record PersonnelBranch(string Id, string Title);

public record PersonnelCalendar(string TodayShamsi, string TomorrowShamsi, string Next7EndShamsi);

public class PersonnelProfileHeaderDto
{
    public string PersonnelId { get; set; }
    public string Name { get; set; }
    public string Code { get; set; }
    public string BranchTitle { get; set; }
    public string EmploymentStatus { get; set; }
    /// <summary><c>self</c> | <c>manager</c>, decided by the server.</summary>
    public string Viewer { get; set; }
    public List<PersonnelRole> Roles { get; set; } = [];
    /// <summary>The system has no branches; always empty.</summary>
    public List<PersonnelBranch> Branches { get; set; } = [];
    public Dictionary<string, bool> Sections { get; set; }
    public PersonnelCalendar Calendar { get; set; }
}

public record PersonnelSource(string Kind, string Id, bool CanOpen);

/// <summary>One row of a list section; a section fills only its own columns.</summary>
public class PersonnelRow
{
    public string Id { get; set; }
    public string Title { get; set; }
    public List<string> RoleIds { get; set; } = [];
    public string Status { get; set; }
    public string StatusTitle { get; set; }
    public string Detail { get; set; }
    public PersonnelSource Source { get; set; }
    public string Branch { get; set; }
    public string Date { get; set; }
    public string Due { get; set; }
    public string Actor { get; set; }
    public string Type { get; set; }
    public string Stage { get; set; }
    public string Start { get; set; }
    public string End { get; set; }

    /// <summary>Jalali <c>yyyy/MM/dd</c> the date filter compares; not sent.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string DateKey { get; set; }
}

public record PersonnelMetric(string Label, long? Value, string Detail = null, string Tone = null);

public record PersonnelShiftCard(string Title, string Branch, string Start, string End);

public record PersonnelRoleMetric(string Id, string Title, int Count);

public record PersonnelField(string Label, string Value);

public abstract record PersonnelSection(string PersonnelId, string Section);

public record PersonnelList(string PersonnelId, string Section, List<PersonnelRow> Items, int TotalCount,
    List<PersonnelMetric> Metrics, string Notice) : PersonnelSection(PersonnelId, Section);

public record PersonnelOverview(string PersonnelId) : PersonnelSection(PersonnelId, "overview")
{
    public List<PersonnelMetric> Metrics { get; init; }
    public List<PersonnelShiftCard> TodayShifts { get; init; }
    public List<PersonnelRow> NextTasks { get; init; }
    /// <summary>Confirmed work per role. Actual performers are not recorded, so it stays empty.</summary>
    public List<PersonnelRoleMetric> RoleMetrics { get; init; } = [];
    public string PeriodLabel { get; init; }
    public string ShiftMessage { get; init; }
    public List<string> Notices { get; init; }
}

public record PersonnelInfo(string PersonnelId, List<PersonnelField> Fields, List<string> Notes)
    : PersonnelSection(PersonnelId, "personal");
