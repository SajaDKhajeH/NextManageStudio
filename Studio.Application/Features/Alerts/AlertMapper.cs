using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts;

public static class AlertMapper
{
    /// <summary>Marks a database value as UTC so it serializes with a trailing <c>Z</c> (the client parses it as an instant).</summary>
    public static DateTime Utc(DateTime value) => DateTime.SpecifyKind(value, DateTimeKind.Utc);
    public static DateTime? Utc(DateTime? value) => value is null ? null : Utc(value.Value);

    public static string[] CategoryNames => Enum.GetValues<AlertCategory>().Select(AlertCatalog.CategoryName).ToArray();

    public static AlertRuleDto ToDto(AlertRule rule, IAlertStore store)
    {
        var s = AlertScope.From(rule.Scopes);
        return new AlertRuleDto
        {
            Id = rule.Id,
            Title = rule.Title,
            Condition = rule.Condition,
            Category = AlertCatalog.CategoryName(rule.Category),
            ThresholdHours = rule.ThresholdHours,
            MinDebtAmount = rule.MinDebtAmount,
            StageIds = s.StageIds.ToList(),
            StatusIds = s.StatusIds.ToList(),
            ProjectTypeIds = s.ProjectTypeIds.ToList(),
            TrackTypeIds = s.TrackTypeIds.ToList(),
            TrackStatusIds = s.TrackStatusIds.ToList(),
            Priority = AlertCatalog.PriorityName(rule.Priority),
            Recipients = AlertRuleRules.RecipientNames(rule.Recipients).ToList(),
            ReminderHours = rule.ReminderHours,
            EscalateHours = rule.EscalateHours,
            CriticalHours = rule.CriticalHours,
            Sms = rule.Sms,
            Enabled = rule.Enabled,
            Version = store.VersionOf(rule.RowVersion),
        };
    }

    public static AlertSettingsDto ToDto(AlertSettings s, IAlertStore store) => new()
    {
        Enabled = s.Enabled,
        CategoryEnabled = Enum.GetValues<AlertCategory>().ToDictionary(AlertCatalog.CategoryName, s.IsCategoryEnabled),
        DigestEnabled = s.DigestEnabled,
        DigestTime = s.DigestTime.ToString("HH:mm"),
        Version = store.VersionOf(s.RowVersion),
    };

    public static Dictionary<string, AlertCapabilityDto> Capabilities()
        => AlertCatalog.Conditions.ToDictionary(c => c.Key, c => new AlertCapabilityDto { Supported = c.Supported, Reason = c.UnsupportedReason });

    public static string EventLabel(AlertEventType type) => type switch
    {
        AlertEventType.Created => "ایجاد هشدار",
        AlertEventType.Read => "مشاهده",
        AlertEventType.Accepted => "پذیرش رسیدگی",
        AlertEventType.Snoozed => "تعویق یادآوری",
        AlertEventType.Reminder => "یادآوری",
        AlertEventType.Escalated => "ارجاع به مدیر",
        AlertEventType.PriorityRaised => "تشدید به بحرانی",
        AlertEventType.Resolved => "رفع شدن شرط",
        AlertEventType.Cancelled => "لغو هشدار",
        AlertEventType.RuleChanged => "تغییر قانون",
        AlertEventType.SettingsChanged => "تغییر تنظیمات",
        AlertEventType.NotificationFailed => "خطا در ارسال اعلان",
        _ => "رویداد",
    };

    public static string SourceKindName(AlertSourceKind kind) => kind.ToString().ToLowerInvariant();
}
