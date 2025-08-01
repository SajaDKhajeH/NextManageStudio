namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForDesigner;

public class GetAllProjectsWithDetailForDesignerQuery : IRequest<Result<List<GetAllProjectsWithDetailForDesignerViewModel>>>
{
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public Guid? FamilyId { get; set; }
    public Guid? ProjectTypeId { get; set; }
    public Guid? DesignerId { get; set; }
    public Guid? PhotographerId { get; set; }
    public Guid? EditorId { get; set; }
    public Guid? VideographerId { get; set; }
}
