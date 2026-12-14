namespace Studio.Domain.Entities.Surveys;

/// <summary>
/// Questionnaire. Editing only ever touches the draft (<see cref="Name"/>/<see cref="DraftQuestionsJson"/>);
/// customers see the immutable <see cref="SurveyTemplateVersion"/> that was published when their invitation was created.
/// </summary>
public class SurveyTemplate : BaseEntity
{
    public string Name { get; set; }
    public SurveyTemplateType Type { get; set; }
    public bool IsActive { get; set; }

    /// <summary>Project status this questionnaire is sent for. Null only on legacy (pre-V6) templates.</summary>
    public long? ProjectStatusId { get; set; }

    /// <summary>Draft questions, serialized by the Application layer (<c>SurveyQuestionDto[]</c>).</summary>
    public string DraftQuestionsJson { get; set; }

    public long? PublishedVersionId { get; set; }
    public SurveyTemplateVersion PublishedVersion { get; set; }

    public ICollection<SurveyTemplateVersion> Versions { get; set; } = [];
}
