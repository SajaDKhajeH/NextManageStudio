namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatuses;

public class GetProjectStatusesDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public int Priority { get; set; }
    public string Color { get; set; }
    public bool Active { get; set; }
    public bool Failed { get; set; }
    public bool IsSuccess { get; set; }
}
