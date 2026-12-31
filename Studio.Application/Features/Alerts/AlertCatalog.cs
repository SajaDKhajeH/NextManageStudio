using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

/// <summary>Static facts about one alert condition. The keys are the contract with the frontend catalog (<c>alert-engine.js</c>).</summary>
/// <param name="DayBased">The source is a calendar day, not an instant: «near» lasts from N days before to the end of that day,
/// «past» starts the day after (see <see cref="AlertEvaluator.ThresholdReached"/>).</param>
public sealed record AlertConditionInfo(
    string Key,
    AlertCategory Category,
    bool TimeBased,
    bool Money = false,
    bool ProjectFilters = false,
    bool StageFilter = false,
    bool TrackFilters = false,
    bool StatusRequired = false,
    bool TypeRequired = false,
    bool StageRequired = false,
    bool DayBased = false,
    bool PositiveThreshold = false,
    bool Legacy = false,
    string UnsupportedReason = null)
{
    /// <summary>Only a supported condition can be enabled; an unsupported one is never guessed or activated.</summary>
    public bool Supported => UnsupportedReason == null;
}

/// <summary>
/// The condition catalog and its capability status. A condition becomes supported only when its authoritative data
/// source (including a reliable entry/transition timestamp where one is needed) exists and the evaluator reads it.
/// </summary>
public static class AlertCatalog
{
    private const string NextPhase = "این شرط در فاز بعدی فعال می‌شود";
    private const string NoInstallments = "منبع سررسید اقساط در دسترس نیست";
    private const string NoComplaint = "منبع نارضایتی پرونده‌ها تعریف نشده است";
    private const string Legacy = "قانون قدیمی و در این نسخه پشتیبانی نمی‌شود";
    private const string NoCompletion = "ثبت واقعی انجام شدن جلسه در سیستم وجود ندارد و از گذشتن زمان نوبت نمی‌توان آن را حدس زد";
    private const string SourcePending = "برای این شرط در سیستم منبع معتبر (موعد تحویل یا مسئول پروژه) ثبت نمی‌شود";

    private static readonly AlertConditionInfo[] All =
    [
        new("finance_debt_last_project", AlertCategory.Finance, true, Money: true),
        new("finance_debt_amount", AlertCategory.Finance, false, Money: true),
        new("finance_delivered_debt", AlertCategory.Finance, true, Money: true, ProjectFilters: true, UnsupportedReason: SourcePending),
        new("finance_installment_overdue", AlertCategory.Finance, true, Money: true, UnsupportedReason: NoInstallments),
        new("finance_cheque_due", AlertCategory.Finance, true, PositiveThreshold: true, DayBased: true),
        new("finance_cheque_overdue", AlertCategory.Finance, true, DayBased: true),
        new("finance_cheque_bounced", AlertCategory.Finance, false),

        new("project_overdue", AlertCategory.Project, true, ProjectFilters: true, UnsupportedReason: SourcePending),
        new("project_due", AlertCategory.Project, true, ProjectFilters: true, PositiveThreshold: true, UnsupportedReason: SourcePending),
        new("project_stalled", AlertCategory.Project, true, ProjectFilters: true, StatusRequired: true),
        new("project_inactive", AlertCategory.Project, true, ProjectFilters: true, UnsupportedReason: SourcePending),
        new("project_no_owner", AlertCategory.Project, false, ProjectFilters: true, UnsupportedReason: SourcePending),
        // A project time whose photos, film or album have no delivery date; the clock starts when the project was registered.
        new("project_no_due", AlertCategory.Project, true, ProjectFilters: true),
        new("project_ready", AlertCategory.Project, true, ProjectFilters: true, StatusRequired: true),
        // Work sent back for correction that nobody has corrected yet.
        new("project_correction", AlertCategory.Project, true, ProjectFilters: true),
        // Nobody is named for the execution team and the time is near. Only the project types the manager picks.
        new("project_no_team", AlertCategory.Project, true, ProjectFilters: true, TypeRequired: true, PositiveThreshold: true, DayBased: true),
        // Stands in the board step the manager calls «ready» and has not been handed over (status «موفق»).
        new("project_ready_step", AlertCategory.Project, true, ProjectFilters: true, StageFilter: true, StageRequired: true),
        new("project_task_overdue", AlertCategory.Project, true, ProjectFilters: true, Legacy: true, UnsupportedReason: Legacy),

        .. StageConditions(AlertCategory.Photo, "photo"),
        .. StageConditions(AlertCategory.Video, "video"),
        .. StageConditions(AlertCategory.Album, "album"),

        new("track_overdue", AlertCategory.Track, true, TrackFilters: true),
        new("track_due", AlertCategory.Track, true, TrackFilters: true, PositiveThreshold: true),
        new("track_inactive", AlertCategory.Track, true, TrackFilters: true),
        new("track_no_owner", AlertCategory.Track, false, TrackFilters: true),
        new("track_no_next", AlertCategory.Track, false, TrackFilters: true),
        new("track_complaint", AlertCategory.Track, true, TrackFilters: true, UnsupportedReason: NoComplaint),

        new("schedule_due", AlertCategory.Schedule, true, PositiveThreshold: true),
        new("schedule_no_project", AlertCategory.Schedule, true, UnsupportedReason: NoCompletion),
        new("schedule_no_deposit", AlertCategory.Schedule, true),
        // Booking-website requests waiting for a person (receipt not reviewed, or paid for a time that is gone).
        new("site_request_unreviewed", AlertCategory.Schedule, true),
    ];

    private static IEnumerable<AlertConditionInfo> StageConditions(AlertCategory category, string prefix) =>
    [
        new($"{prefix}_stalled", category, true, ProjectFilters: true, StageFilter: true, UnsupportedReason: NextPhase),
        new($"{prefix}_due", category, true, ProjectFilters: true, StageFilter: true, PositiveThreshold: true, DayBased: true),
        new($"{prefix}_overdue", category, true, ProjectFilters: true, StageFilter: true, DayBased: true),
        new($"{prefix}_inactive", category, true, ProjectFilters: true, StageFilter: true, UnsupportedReason: NextPhase),
        new($"{prefix}_no_owner", category, false, ProjectFilters: true, StageFilter: true, UnsupportedReason: NextPhase),
    ];

    private static readonly Dictionary<string, AlertConditionInfo> ByKey = All.ToDictionary(x => x.Key, StringComparer.Ordinal);

    public static IReadOnlyCollection<AlertConditionInfo> Conditions => All;

    public static AlertConditionInfo Find(string key) => key != null && ByKey.TryGetValue(key, out var info) ? info : null;

    /// <summary>The item category that holds the stages of a production workflow.</summary>
    public static Categories? StageItemCategory(AlertCategory category) => category switch
    {
        AlertCategory.Photo => Categories.DesignerSteps,
        AlertCategory.Video => Categories.EditorSteps,
        AlertCategory.Album => Categories.AlbumSteps,
        _ => null,
    };

    // Wire names (lower-case) used by the frontend.
    public static string CategoryName(AlertCategory c) => c.ToString().ToLowerInvariant();
    public static bool TryParseCategory(string s, out AlertCategory c)
        => Enum.TryParse(s, true, out c) && Enum.IsDefined(c) && string.Equals(s, CategoryName(c), StringComparison.OrdinalIgnoreCase);

    public static string PriorityName(AlertPriority p) => p.ToString().ToLowerInvariant();
    public static bool TryParsePriority(string s, out AlertPriority p)
        => Enum.TryParse(s, true, out p) && Enum.IsDefined(p) && string.Equals(s, PriorityName(p), StringComparison.OrdinalIgnoreCase);
}
