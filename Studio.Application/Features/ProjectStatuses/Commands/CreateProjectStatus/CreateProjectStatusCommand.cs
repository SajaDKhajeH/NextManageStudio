namespace Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;

public class CreateProjectStatusCommand : IRequest<Result<long>>
{
    public string Title { get; set; }
    public string Description { get; set; }
    public int Priority { get; set; }
    public bool Active { get; set; }
    public byte Step { get; set; }
    public string Color { get; set; }
}
