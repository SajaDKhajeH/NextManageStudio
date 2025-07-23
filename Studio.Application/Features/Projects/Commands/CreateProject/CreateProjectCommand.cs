using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IRequest<Result<Guid>>
{
    public string ProjectTitle { get; set; }
    public Guid FamilyId { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public bool IsForce { get; set; }
    public Guid? DesignerId { get; set; }
    public string PhotoBaseDir { get; set; }
    public Guid? EditorId { get; set; }
    public string VideoBaseDir { get; set; }
    public List<ProjectCheckListItemModel> CheckListItems { get; set; }
    public List<ProjectFileItemModel> Photos { get; set; }
    public List<ProjectFileItemModel> Videos { get; set; }
    public List<ProjectMaterialModel> Materials { get; set; }
    public List<ProjectLocationModel> Locations { get; set; }
}
public class ProjectFileItemModel
{
    public Guid Id { get; set; }
    public string Code { get; set; }
    public string Desc { get; set; }
    public Guid? Grapher { get; set; }
}
public class ProjectMaterialModel
{
    public Guid Id { get; set; }
    public decimal Expense { get; set; }
    public string Desc { get; set; }
    public TitleModel Material { get; set; }
}
public class ProjectLocationModel
{
    public Guid Id { get; set; }
    public decimal Expense { get; set; }
    public string Desc { get; set; }
    public TitleModel Location { get; set; }
}
public class ProjectCheckListItemModel
{
    public Guid ItemId { get; set; }
    public bool IsDone { get; set; }
    public string Description { get; set; }
}
