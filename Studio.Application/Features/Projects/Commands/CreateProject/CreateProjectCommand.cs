using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Dtos;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IProjectUpsert, IRequest<Result<Guid>>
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
