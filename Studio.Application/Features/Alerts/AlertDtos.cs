namespace Studio.Application.Features.Alerts;

public class AlertRuleDto
{
    public long? Id { get; set; }
    public string Title { get; set; }
    public string Condition { get; set; }
    public string Category { get; set; }
    public int ThresholdHours { get; set; }
    public long? MinDebtAmount { get; set; }
    public List<long> StageIds { get; set; } = [];
    public List<long> StatusIds { get; set; } = [];
    public List<long> ProjectTypeIds { get; set; } = [];
    public List<long> TrackTypeIds { get; set; } = [];
    public List<long> TrackStatusIds { get; set; } = [];
    public string Priority { get; set; }
    public List<string> Recipients { get; set; } = [];
    public int ReminderHours { get; set; }
    public int EscalateHours { get; set; }
    public int CriticalHours { get; set; }
    public bool Sms { get; set; }
    public bool Enabled { get; set; }
    /// <summary>Opaque optimistic-concurrency token; echo it back unchanged on edit.</summary>
    public string Version { get; set; }
}

public class AlertSettingsDto
{
    public bool Enabled { get; set; }
    public Dictionary<string, bool> CategoryEnabled { get; set; } = new();
    public bool DigestEnabled { get; set; }
    /// <summary>Studio-local <c>HH:mm</c>.</summary>
    public string DigestTime { get; set; }
    public string Version { get; set; }
}

public sealed class AlertEventDto
{
    public DateTime At { get; set; }
    public string Type { get; set; }
}

public sealed class AlertDto
{
    public long Id { get; set; }
    public long RuleId { get; set; }
    public string Condition { get; set; }
    public string Category { get; set; }
    public string Kind { get; set; }
    public long EntityId { get; set; }
    public long SourceId { get; set; }
    public string Title { get; set; }
    public string Customer { get; set; }
    public string Owner { get; set; }
    public string Priority { get; set; }
    public string Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
    public DateTime? ResolvedAt { get; set; }
    public bool IsRead { get; set; }
    public string AcceptedBy { get; set; }
    public DateTime? SnoozeUntil { get; set; }
    public bool Escalated { get; set; }
    public string Detail { get; set; }
    public long? FamilyId { get; set; }
    public List<AlertEventDto> Events { get; set; } = [];
}

public sealed class AlertSummaryDto
{
    /// <summary>The studio has switched its Alert Center on (only filled by GET /Alert/Summary).</summary>
    public bool Enabled { get; set; }
    public int ActiveCount { get; set; }
    public int CriticalCount { get; set; }
    public int ImportantCount { get; set; }
    public int UnreadCount { get; set; }
    public int EscalatedCount { get; set; }
    public Dictionary<string, int> CategoryCounts { get; set; } = new();
}

public sealed class AlertReportGroupDto
{
    public string Title { get; set; }
    public int TotalCount { get; set; }
    public int ActiveCount { get; set; }
    public int ResolvedCount { get; set; }
    public int CancelledCount { get; set; }
}

public sealed class AlertReportDto
{
    public string PeriodLabel { get; set; }
    public double? AvgResolutionHours { get; set; }
    public int EscalatedCount { get; set; }
    public List<AlertReportGroupDto> Groups { get; set; } = [];
}

public sealed class AlertCapabilityDto
{
    public bool Supported { get; set; }
    public string Reason { get; set; }
}

public sealed class AlertWorkspaceDto
{
    public int SchemaVersion { get; set; } = 2;
    public string Currency { get; set; }
    public bool CanManage { get; set; }
    public List<AlertDto> Alerts { get; set; } = [];
    public int TotalCount { get; set; }
    public AlertSummaryDto Summary { get; set; }
    public AlertSettingsDto Settings { get; set; }
    public Dictionary<string, AlertCapabilityDto> Capabilities { get; set; } = new();
    public List<AlertRuleDto> Rules { get; set; } = [];
    public AlertReportDto Report { get; set; }
}

public sealed class AlertLookupItemDto
{
    public long Id { get; set; }
    public string Title { get; set; }
}

public sealed class AlertLookupsDto
{
    public List<AlertLookupItemDto> Statuses { get; set; } = [];
    public List<AlertLookupItemDto> ProjectTypes { get; set; } = [];
    public List<AlertLookupItemDto> TrackTypes { get; set; } = [];
    /// <summary>Tracking statuses are not configurable in this system: always empty (only "all open cases" can be chosen).</summary>
    public List<AlertLookupItemDto> TrackStatuses { get; set; } = [];
    public List<AlertLookupItemDto> Users { get; set; } = [];
    public Dictionary<string, List<AlertLookupItemDto>> Stages { get; set; } = new();
}
