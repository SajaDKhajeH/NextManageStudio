namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailQuery : IRequest<Result<List<GetAllProjectsWithDetailViewModel>>>
{
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public Guid? FamilyId { get; set; }
    public Guid? ProjectTypeId { get; set; }
    public Guid? DesignerId { get; set; }
    public Guid? PhotographerId { get; set; }
    public Guid? EditorId { get; set; }
    public Guid? VideographerId { get; set; }
    public Guid? DesignerStep { get; set; }
    public Guid? EditorStep { get; set; }
    public Guid? CreatorId { get; set; }
}
