using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Queries.GetCheckList;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IRequest<Result<Guid>>
{
    public string ProjectTitle { get; set; }
    public Guid ProjectTypeId { get; set; }
    public Guid? ScheduleId { get; set; }
    public Guid FamilyId { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public bool IsForce { get; set; }
    public Guid? DesignerId { get; set; }
    public string PhotoBaseDir { get; set; }
    public Guid? EditorId { get; set; }
    public string VideoBaseDir { get; set; }
    public List<ProjectCheckListDto> CheckList { get; set; }
    public List<ProjectFileItemModel> Photos { get; set; }
    public List<ProjectFileItemModel> Videos { get; set; }
    public List<ProjectMaterialModel> Materials { get; set; }
    public List<ProjectLocationModel> Locations { get; set; }
}
public class ProjectFileItemModel
{
    public Guid? Id { get; set; }
    public string Code { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Worker { get; set; }
}
public class ProjectMaterialModel
{
    public Guid? Id { get; set; }
    public decimal Expense { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Material { get; set; }
}
public class ProjectLocationModel
{
    public Guid? Id { get; set; }
    public decimal Expense { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Location { get; set; }
}