namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IRequest<Result<Guid>>
{
    public string Title { get; set; }
    public Guid FamilyId { get; set; }
    public string StartDate { get; set; }
    public string PicturesDirectory { get; set; }
    public string VideosDirectory { get; set; }
    public bool IsForce { get; set; }
    public Guid? DesignerId { get; set; }
    public Guid? EditorId { get; set; }
    public List<ProjectCheckListItemModel> CheckListItems { get; set; }
}
public class ProjectCheckListItemModel
{
    public Guid ItemId { get; set; }
    public bool IsDone { get; set; }
    public string Description { get; set; }
}
