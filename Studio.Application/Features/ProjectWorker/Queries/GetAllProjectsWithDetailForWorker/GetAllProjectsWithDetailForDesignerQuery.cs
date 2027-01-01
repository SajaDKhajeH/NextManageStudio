using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetailForWorker;

public class GetAllProjectsWithDetailForWorkerQuery : IRequest<Result<List<GetAllProjectsWithDetailForWorkerVM>>>
{
    public CheckListCategories? Category { get; set; }
    public string SearchText { get; set; }
    public long? FamilyId { get; set; }
    public long? CreatorId { get; set; }
    public long? ProjectTypeId { get; set; }
    public long? DesignerId { get; set; }
    public long? EditorId { get; set; }
    public int LastStepChangeDaysGone { get; set; }
    public bool? OnlyForce { get; set; }
    /// <summary>Most projects to return for each step; empty or not positive returns all of them.</summary>
    public int? TakePerStep { get; set; }
    /// <summary>Returns only the projects of this step (used to reload one column of the board).</summary>
    public long? StepId { get; set; }
    /// <summary>Only projects with unfinished work whose delivery date has passed.</summary>
    public bool? OnlyOverdue { get; set; }
    /// <summary>Order inside a step, applied before <see cref="TakePerStep"/>: newest (default), oldest, code or nearDeadline.</summary>
    public string SortBy { get; set; }
}
