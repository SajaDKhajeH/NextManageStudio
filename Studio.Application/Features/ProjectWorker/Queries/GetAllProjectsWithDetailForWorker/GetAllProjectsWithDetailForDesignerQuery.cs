using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQuery : IRequest<Result<List<GetAllProjectsWithDetailForWorkerViewModel>>>
{
    public CheckListCategories? Category { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public long? FamilyId { get; set; }
    public long? ProjectTypeId { get; set; }
    public long? DesignerId { get; set; }
    public long? PhotographerId { get; set; }
    public long? EditorId { get; set; }
    public long? VideographerId { get; set; }
}
