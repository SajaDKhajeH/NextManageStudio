namespace Studio.Domain.Enums;

/// <summary>Stage a questionnaire belongs to (UI: «تجربه عکاسی» / «تحویل محصول»).</summary>
public enum SurveyTemplateType : byte
{
    Shoot = 1,
    Delivery = 2
}

/// <summary>Project event that triggers a survey rule.</summary>
public enum SurveyEvent : byte
{
    ShootingCompleted = 1,
    DeliveryCompleted = 2,
    PhotoDelivered = 3,
    FilmDelivered = 4,
    AlbumDelivered = 5,
    /// <summary>Actual configured project status reached (V6). Only value new rules use.</summary>
    ProjectStatusChanged = 6
}

/// <summary>Who receives the survey SMS.</summary>
public enum SurveyReceiver : byte
{
    Mother = 1,
    Father = 2,
    Manual = 3
}

/// <summary>Whether an invitation is sent automatically or waits for secretary approval.</summary>
public enum SurveySendMode : byte
{
    Auto = 1,
    Manual = 2
}

/// <summary>How delivery-stage surveys are produced.</summary>
public enum SurveyDeliveryPolicy : byte
{
    /// <summary>One survey after every applicable item is delivered (default).</summary>
    Combined = 1,
    Separate = 2,
    PerRule = 3
}

/// <summary>Invitation lifecycle. Persisted as tinyint — never renumber.</summary>
public enum SurveyInvitationStatus : byte
{
    /// <summary>Waits for staff approval (manual mode or manual receiver).</summary>
    Manual = 1,
    /// <summary>Approved/automatic; waits for its due time.</summary>
    Scheduled = 2,
    /// <summary>Claimed by the dispatcher; the provider outcome is not known yet.</summary>
    Queued = 3,
    /// <summary>The provider accepted the initial SMS. Expiry starts here.</summary>
    Sent = 4,
    Answered = 5,
    Expired = 6,
    Cancelled = 7,
    Failed = 8
}

public enum SurveyFollowupStatus : byte
{
    Open = 1,
    InProgress = 2,
    Resolved = 3
}
