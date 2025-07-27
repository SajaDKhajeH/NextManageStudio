namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatus;

public class GetProjectStatusDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public byte Step { get; set; }
    public bool Active { get; set; }
    public string Color { get; set; }
    public string Description { get; set; }
}
