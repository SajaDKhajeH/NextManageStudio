namespace Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

public class GetWorkerStepsDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public string Color { get; set; }
    /// <summary>Always true: who sees a step moves cards from it (<see cref="StepAccess"/>). Only for pages still open from before 2026-12-30.</summary>
    public bool CanGoNext => true;
    /// <inheritdoc cref="CanGoNext"/>
    public bool CanGoPre => true;
}
