namespace Studio.Application.Features.Projects.Dtos;

public class ProjectCheckListDto
{
    public Guid ItemId { get; set; }
    public string Title { get; set; }
    public bool? IsDone { get; set; }
    public string DoneBy { get; set; }
    public string DoneTime { get; set; }
    public int Priority { get; set; }
}
