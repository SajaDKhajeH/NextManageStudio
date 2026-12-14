namespace Studio.Domain.Entities.Surveys;

/// <summary>Project type a survey rule applies to. A rule with no rows applies to every type.</summary>
public class SurveyRuleProjectType : BaseTenantEntity
{
    public long RuleId { get; set; }
    public SurveyRule Rule { get; set; }
    public long ProjectTypeId { get; set; }
}
