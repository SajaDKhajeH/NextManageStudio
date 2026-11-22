using Studio.Domain.Enums;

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
}
