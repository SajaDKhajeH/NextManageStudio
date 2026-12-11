namespace Studio.Domain.Entities.Surveys;

/// <summary>Immutable published snapshot of a template. Never updated or deleted after creation.</summary>
public class SurveyTemplateVersion : BaseEntity
{
    public long TemplateId { get; set; }
    public SurveyTemplate Template { get; set; }
    public int Number { get; set; }
    public string Name { get; set; }
    public long? ProjectStatusId { get; set; }
    public string QuestionsJson { get; set; }
}
