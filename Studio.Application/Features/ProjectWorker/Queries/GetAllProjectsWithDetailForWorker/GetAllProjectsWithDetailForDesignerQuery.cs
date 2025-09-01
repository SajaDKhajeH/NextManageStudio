using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQuery : IRequest<Result<List<GetAllProjectsWithDetailForWorkerViewModel>>>
{
    public CheckListCategories? Category { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public Guid? FamilyId { get; set; }
    public Guid? ProjectTypeId { get; set; }
    public Guid? DesignerId { get; set; }
    public Guid? PhotographerId { get; set; }
    public Guid? EditorId { get; set; }
    public Guid? VideographerId { get; set; }
}
