namespace Studio.Domain.Enums;

/// <summary>The seven alert categories (Alert Center V2). Values are persisted: never renumber.</summary>
public enum AlertCategory : byte
{
    Finance = 1,
    Project = 2,
    Photo = 3,
    Video = 4,
    Album = 5,
    Track = 6,
    Schedule = 7,
}

public enum AlertPriority : byte
{
    Normal = 1,
    Important = 2,
    Critical = 3,
}

/// <summary>Cancelled (rule/category/module turned off, scope changed) is deliberately distinct from Resolved (source really fixed).</summary>
public enum AlertStatus : byte
{
    Active = 1,
    Resolved = 2,
    Cancelled = 3,
}

/// <summary>What the alert's <c>SourceId</c> points to.</summary>
public enum AlertSourceKind : byte
{
    Project = 1,
    Track = 2,
    Family = 3,
    Installment = 4,
    Schedule = 5,
    Cheque = 6,
}

/// <summary>Which scope list of a rule a <see cref="Entities.Alerts.AlertRuleScope"/> row belongs to.</summary>
public enum AlertScopeKind : byte
{
    Stage = 1,
    ProjectStatus = 2,
    ProjectType = 3,
    TrackType = 4,
    TrackStatus = 5,
}

/// <summary>Who receives a rule's alerts. <see cref="Owner"/> = the user responsible for the source, if they may view alerts.</summary>
[Flags]
public enum AlertRecipients : byte
{
    None = 0,
    Admin = 1,
    Secretary = 2,
    Owner = 4,
}

public enum AlertEventType : byte
{
    Created = 1,
    Read = 2,
    Accepted = 3,
    Snoozed = 4,
    Reminder = 5,
    Escalated = 6,
    PriorityRaised = 7,
    Resolved = 8,
    Cancelled = 9,
    RuleChanged = 10,
    SettingsChanged = 11,
    NotificationFailed = 12,
    NotificationSent = 13,
}

public enum AlertOutboxKind : byte
{
    Initial = 1,
    Reminder = 2,
    Escalation = 3,
    Digest = 4,
}

public enum AlertOutboxStatus : byte
{
    Pending = 1,
    Sent = 2,
    Failed = 3,
    Cancelled = 4,
    Skipped = 5,
}

/// <summary>Which workflow a <see cref="Entities.Alerts.ProductionTransition"/> belongs to.</summary>
public enum ProductionTransitionKind : byte
{
    ProjectStatus = 1,
    PhotoStage = 2,
    VideoStage = 3,
    AlbumStage = 4,
}
