using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQuery : IRequest<Result<List<GetAllProjectsWithDetailForWorkerVM>>>
{
    public CheckListCategories? Category { get; set; }
    public string? SearchText { get; set; }
    public long? FamilyId { get; set; }
    public long? CreatorId { get; set; }
    public long? DesignerId { get; set; }
    public long? EditorId { get; set; }
    public int LastStepChangeDaysGone { get; set; }
    public bool? OnlyForce { get; set; }
}
