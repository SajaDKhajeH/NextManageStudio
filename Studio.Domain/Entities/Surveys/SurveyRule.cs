namespace Studio.Domain.Entities.Surveys;

/// <summary>Links a project event to a questionnaire, a receiver and a send delay.</summary>
public class SurveyRule : BaseEntity
{
    public string Name { get; set; }
    public SurveyEvent Event { get; set; }
    public long TemplateId { get; set; }
    public SurveyTemplate Template { get; set; }
    public int DelayHours { get; set; }
    public SurveyReceiver Receiver { get; set; }
    public SurveySendMode Mode { get; set; }
    public bool IsActive { get; set; }

    /// <summary>One reminder SMS for unanswered invitations of this rule (also needs the global reminder setting).</summary>
    public bool Reminder { get; set; } = true;

    /// <summary>Trigger: the project status that starts this rule. Null only on legacy rules (kept inactive).</summary>
    public long? ProjectStatusId { get; set; }

    /// <summary>Empty = all project types.</summary>
    public ICollection<SurveyRuleProjectType> ProjectTypes { get; set; } = [];
}
