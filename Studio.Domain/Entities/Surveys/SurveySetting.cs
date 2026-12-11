namespace Studio.Domain.Entities.Surveys;

/// <summary>Survey module settings — exactly one row per tenant (unique index on TenantId).</summary>
public class SurveySetting : BaseEntity
{
    public bool Enabled { get; set; }
    public SurveyDeliveryPolicy DeliveryPolicy { get; set; } = SurveyDeliveryPolicy.PerRule;
    /// <summary>An overall score ≤ this value counts as dissatisfaction (1–3).</summary>
    public int LowThreshold { get; set; } = 2;
    public bool AutoFollowup { get; set; } = true;
    /// <summary>Tracking case type (Item, category TrackType) used for low-answer follow-ups.</summary>
    public long? TrackingTypeId { get; set; }
    public long? FollowupAssigneeUserId { get; set; }
    public int FollowupWithinHours { get; set; } = 4;
    public bool Reminder { get; set; } = true;
    public int ReminderHours { get; set; } = 48;
    public int ExpiryDays { get; set; } = 14;
    public bool ConsentRequired { get; set; } = true;
    public string SmsInitialText { get; set; }
    public string SmsReminderText { get; set; }

    /// <summary>When the switch last went off → on. Transitions before this instant never create invitations (no backlog).</summary>
    public DateTime? EnabledAtUtc { get; set; }
    /// <summary>Last <c>ProductionTransition.Id</c> already looked at by the invitation builder.</summary>
    public long LastTransitionId { get; set; }
}
