namespace Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;

public class GetWorkerStepsDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public string Color { get; set; }
    public bool CanGoNext { get; internal set; }
    public bool CanGoPre { get; internal set; }
}
