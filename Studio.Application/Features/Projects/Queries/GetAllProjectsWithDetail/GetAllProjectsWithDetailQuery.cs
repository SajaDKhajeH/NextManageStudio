namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQuery : IRequest<Result<List<GetAllProjectsWithDetailVM>>>
{
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public long? FamilyId { get; set; }
    public long? ProjectTypeId { get; set; }
    public long? DesignerId { get; set; }
    public long? PhotographerId { get; set; }
    public long? EditorId { get; set; }
    public long? VideographerId { get; set; }
    public long? DesignerStep { get; set; }
    public long? EditorStep { get; set; }
    public long? CreatorId { get; set; }
    public bool OnlyIndeptedFamilies { get; set; }
    public bool OnlyForce { get; set; }
    public bool RulesNotAgreed { get; set; }
    public bool RulesSmsNotSent { get; set; }
    public string FilterText { get; set; }
}
