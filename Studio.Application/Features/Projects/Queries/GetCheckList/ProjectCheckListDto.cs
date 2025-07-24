namespace Studio.Application.Features.Projects.Queries.GetCheckList;

public class ProjectCheckListDto
{
    public Guid ItemId { get; set; }
    public string Title { get; set; }
    public bool? Done { get; set; }
    public string Creator { get; set; }
    public string DateTime { get; set; }
    public int Priority { get; set; }
}
