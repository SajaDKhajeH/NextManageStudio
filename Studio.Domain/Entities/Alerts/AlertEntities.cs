namespace Studio.Domain.Entities.Alerts;

// Alert Center V2. None of these rows has foreign keys to User/Person: alert history and audit must outlive staff changes.
// Times are UTC instants. Tenant-owned: query filters + TenantIntegrityInterceptor apply (ITenantOwned).

/// <summary>One row per tenant. Created lazily with everything off (global switch off, no rules).</summary>
public class AlertSettings : ITenantOwned
{
    public const int DefaultDailySmsCap = 10;
    public static readonly TimeOnly DefaultQuietStart = new(0, 0);
    public static readonly TimeOnly DefaultQuietEnd = new(8, 0);

    public long Id { get; set; }
    public int TenantId { get; set; }

    public bool Enabled { get; set; }
    public bool FinanceEnabled { get; set; } = true;
    public bool ProjectEnabled { get; set; } = true;
    public bool PhotoEnabled { get; set; } = true;
    public bool VideoEnabled { get; set; } = true;
    public bool AlbumEnabled { get; set; } = true;
    public bool TrackEnabled { get; set; } = true;
    public bool ScheduleEnabled { get; set; } = true;

    public bool DigestEnabled { get; set; }
    /// <summary>Studio-local (Asia/Tehran) time of day.</summary>
    public TimeOnly DigestTime { get; set; } = new(9, 0);
    /// <summary>Studio-local date of the last digest: at most one digest per local date, also after a restart.</summary>
    public DateTime? LastDigestLocalDate { get; set; }

    public TimeOnly QuietStart { get; set; } = DefaultQuietStart;
    public TimeOnly QuietEnd { get; set; } = DefaultQuietEnd;
    /// <summary>Alert SMS per recipient per studio-local day. Tunable after field feedback.</summary>
    public int DailySmsCap { get; set; } = DefaultDailySmsCap;

    public DateTime UpdatedAtUtc { get; set; }
    public long? UpdatedById { get; set; }
    public byte[] RowVersion { get; set; }

    public bool IsCategoryEnabled(AlertCategory category) => category switch
    {
        AlertCategory.Finance => FinanceEnabled,
        AlertCategory.Project => ProjectEnabled,
        AlertCategory.Photo => PhotoEnabled,
        AlertCategory.Video => VideoEnabled,
        AlertCategory.Album => AlbumEnabled,
        AlertCategory.Track => TrackEnabled,
        AlertCategory.Schedule => ScheduleEnabled,
        _ => false,
    };
}

public class AlertRule : ITenantOwned
{
    public const int TitleMaxLength = 100;
    public const int ConditionMaxLength = 64;
    public const int MaxThresholdHours = 8760;

    public long Id { get; set; }
    public int TenantId { get; set; }

    public string Title { get; set; }
    /// <summary>Catalog key (e.g. <c>photo_stalled</c>). Immutable after creation.</summary>
    public string Condition { get; set; }
    public AlertCategory Category { get; set; }
    public int ThresholdHours { get; set; }
    /// <summary>Money conditions only, in the tenant's canonical unit; <c>null</c> otherwise.</summary>
    public long? MinDebtAmount { get; set; }
    public AlertPriority Priority { get; set; } = AlertPriority.Important;
    public AlertRecipients Recipients { get; set; }
    public int ReminderHours { get; set; }
    public int EscalateHours { get; set; }
    public int CriticalHours { get; set; }
    public bool Sms { get; set; }
    public bool Enabled { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public long? CreatedById { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public long? UpdatedById { get; set; }
    public byte[] RowVersion { get; set; }

    public ICollection<AlertRuleScope> Scopes { get; set; } = new List<AlertRuleScope>();
}

/// <summary>One selected id of a rule's scope list. No rows of a kind = "all eligible records".</summary>
public class AlertRuleScope : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long RuleId { get; set; }
    public AlertRule Rule { get; set; }
    public AlertScopeKind Kind { get; set; }
    public long ValueId { get; set; }
}

public class Alert : ITenantOwned
{
    public const int DetailMaxLength = 600;
    public const int OccurrenceMaxLength = 64;
    public const int FingerprintMaxLength = 200;
    public const int OwnerIdsMaxLength = 200;

    public long Id { get; set; }
    public int TenantId { get; set; }

    public long RuleId { get; set; }
    public string Condition { get; set; }
    public AlertCategory Category { get; set; }
    public AlertSourceKind SourceKind { get; set; }
    /// <summary>Project id for project/production alerts; family id for debt; track id; schedule id.</summary>
    public long EntityId { get; set; }
    /// <summary>The exact source (production item / obligation / family / track / schedule).</summary>
    public long SourceId { get; set; }
    /// <summary>Distinguishes re-entries of the same source (status/stage + entry instant); <c>"0"</c> when not applicable.</summary>
    public string OccurrenceKey { get; set; } = "0";
    public long? FamilyId { get; set; }

    public string Title { get; set; }
    public string CustomerName { get; set; }
    /// <summary>The one person the source belongs to.</summary>
    public long? OwnerUserId { get; set; }
    /// <summary>Several people share the source (a correction of a project with two designers): <c>,12,15,</c>. Null otherwise.</summary>
    public string OwnerUserIds { get; set; }
    public string OwnerName { get; set; }
    public AlertPriority Priority { get; set; }
    public AlertStatus Status { get; set; } = AlertStatus.Active;
    /// <summary>Plain Persian text with the concrete amount/time/threshold. Never HTML.</summary>
    public string Detail { get; set; }
    /// <summary>Fingerprint of the rule version that produced this alert; a changed fingerprint means "cancelled", not "resolved".</summary>
    public string RuleFingerprint { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? ResolvedAtUtc { get; set; }
    public long? AcceptedById { get; set; }
    public string AcceptedByName { get; set; }
    public DateTime? AcceptedAtUtc { get; set; }
    public bool Escalated { get; set; }
    public DateTime? EscalatedAtUtc { get; set; }
    public DateTime? LastReminderAtUtc { get; set; }
    public byte[] RowVersion { get; set; }
}

/// <summary>Per-user read/snooze state. Snooze never stops escalation.</summary>
public class AlertUserState : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long AlertId { get; set; }
    public long UserId { get; set; }
    public DateTime? ReadAtUtc { get; set; }
    public DateTime? SnoozeUntilUtc { get; set; }
}

/// <summary>Immutable lifecycle/audit history.</summary>
public class AlertEvent : ITenantOwned
{
    public const int TextMaxLength = 300;

    public long Id { get; set; }
    public int TenantId { get; set; }
    /// <summary>Alert id; <c>null</c> for rule/settings audit rows.</summary>
    public long? AlertId { get; set; }
    public long? RuleId { get; set; }
    public DateTime AtUtc { get; set; }
    public AlertEventType Type { get; set; }
    public long? ActorUserId { get; set; }
    /// <summary>Short Persian label / change summary. Never raw private financial data.</summary>
    public string Text { get; set; }
}

/// <summary>Staff SMS work queue + digest delivery log. <see cref="IdempotencyKey"/> is unique per tenant: a retry can never double-send.</summary>
public class AlertOutbox : ITenantOwned
{
    public const int KeyMaxLength = 120;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public long? AlertId { get; set; }
    public long UserId { get; set; }
    public AlertOutboxKind Kind { get; set; }
    public AlertOutboxStatus Status { get; set; } = AlertOutboxStatus.Pending;
    public string IdempotencyKey { get; set; }
    public DateTime DueAtUtc { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public string LastError { get; set; }
}

/// <summary>
/// Append-only record of when a project entered a status / production stage. Recorded from the deployment day on; older
/// records have no row and are treated as "unknown" (never substituted by another date).
/// </summary>
public class ProductionTransition : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long ProjectId { get; set; }
    /// <summary>Navigation so a transition recorded together with a brand-new project gets its id on the same save.</summary>
    public Projects.Project Project { get; set; }
    public ProductionTransitionKind Kind { get; set; }
    public long? FromId { get; set; }
    public long? ToId { get; set; }
    public DateTime EnteredAtUtc { get; set; }
    public long? ChangedById { get; set; }
}
