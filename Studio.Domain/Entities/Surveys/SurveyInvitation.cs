namespace Studio.Domain.Entities.Surveys;

// Runtime rows of the survey module. System-written (workers, anonymous customers), so like the Alert Center rows they
// carry no CreatedById/Person foreign key. Times are UTC instants. Tenant-owned (query filter + TenantIntegrityInterceptor).

/// <summary>One survey sent for one project reaching one status. Unique per (tenant, project, status).</summary>
public class SurveyInvitation : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }

    public long ProjectId { get; set; }
    public long ProjectStatusId { get; set; }
    public long? RuleId { get; set; }
    public long TemplateId { get; set; }
    public long TemplateVersionId { get; set; }
    /// <summary>Frozen <c>{templateId,templateName,projectStatusId,versionId,versionNumber,questions}</c>; never rewritten.</summary>
    public string SnapshotJson { get; set; }
    /// <summary>Title of the status at creation (display only).</summary>
    public string EventTitle { get; set; }

    public SurveyInvitationStatus Status { get; set; }
    public SurveyReceiver Receiver { get; set; }
    /// <summary>Contact actually used / approved (Mother or Father). Null while a manual receiver is unresolved.</summary>
    public SurveyReceiver? ApprovedReceiver { get; set; }
    public SurveySendMode Mode { get; set; }
    public long? ApprovedByUserId { get; set; }

    // ---- snapshots of the policy that applied when the invitation was created
    public int ExpiryDays { get; set; }
    public bool ReminderEnabled { get; set; }
    public int ReminderHours { get; set; }
    public bool ConsentRequired { get; set; }

    public long? TransitionId { get; set; }
    public DateTime EnteredAtUtc { get; set; }
    public DateTime DueAtUtc { get; set; }
    public DateTime? SentAtUtc { get; set; }
    public DateTime? ExpiresAtUtc { get; set; }
    public DateTime? AnsweredAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
    public string StatusReason { get; set; }

    // ---- delivery bookkeeping
    public DateTime? NextAttemptAtUtc { get; set; }
    public int AttemptCount { get; set; }
    public string LastError { get; set; }
    /// <summary>Masked (…1234) number the initial SMS went to.</summary>
    public string RecipientMask { get; set; }
    public string ProviderMessageId { get; set; }
    public DateTime? ReminderDueAtUtc { get; set; }
    public DateTime? ReminderSentAtUtc { get; set; }
    public int ReminderAttemptCount { get; set; }

    // ---- token: lookup hash + recoverable encrypted copy (never stored or logged in clear)
    public string TokenHash { get; set; }
    public string TokenProtected { get; set; }

    public DateTime CreatedAtUtc { get; set; }
    public byte[] RowVersion { get; set; }
}

/// <summary>The one answer of an invitation (unique InvitationId).</summary>
public class SurveyAnswer : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long InvitationId { get; set; }
    public long ProjectId { get; set; }
    /// <summary>JSON object <c>{questionId: value}</c>.</summary>
    public string ResponsesJson { get; set; }
    /// <summary>Overall score (designated overall question, else the average of rating questions); null = no rating.</summary>
    public decimal? Score { get; set; }
    /// <summary>Classification at submission time against the then-current threshold; never recomputed.</summary>
    public bool IsLowAtSubmission { get; set; }
    public DateTime AnsweredAtUtc { get; set; }
}

/// <summary>Follow-up of a low answer (unique AnswerId). The case itself lives in the existing tracking module.</summary>
public class SurveyFollowup : ITenantOwned
{
    public long Id { get; set; }
    public int TenantId { get; set; }
    public long AnswerId { get; set; }
    public SurveyAnswer Answer { get; set; }
    public long ProjectId { get; set; }
    public long? AssigneeUserId { get; set; }
    public SurveyFollowupStatus Status { get; set; }
    public string Note { get; set; }
    public DateTime DueAtUtc { get; set; }
    public long? TrackingCaseId { get; set; }
    public long? LastTrackId { get; set; }
    public int AttemptCount { get; set; }
    public DateTime? NextAttemptAtUtc { get; set; }
    public string LastError { get; set; }
    public DateTime CreatedAtUtc { get; set; }
}
