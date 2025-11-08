using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Dtos;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IProjectUpsert, IRequest<Result<long>>
{
    public string ProjectTitle { get; set; }
    public long ProjectTypeId { get; set; }
    public long? ScheduleId { get; set; }
    public long FamilyId { get; set; }
    public string StartDate { get; set; }
    public string EndDate { get; set; }
    public bool IsForce { get; set; }
    public long? DesignerId { get; set; }
    public string PhotoBaseDir { get; set; }
    public long? EditorId { get; set; }
    public string VideoBaseDir { get; set; }
    public bool HasContract { get; set; }
    public string ContractDate { get; set; }
    public string? ContractUrl { get; set; }
    public List<ProjectCheckListDto> CheckList { get; set; }
    public List<ProjectFileItemModel> Photos { get; set; }
    public List<ProjectFileItemModel> Videos { get; set; }
    public List<ProjectMaterialModel> Materials { get; set; }
    public List<ProjectLocationModel> Locations { get; set; }
    public List<ProjectBeneficiaryModel> Beneficiaries { get; set; }
    public bool HasRule { get; set; }
    public string RulesNotifText { get; set; }
    public string RulesNotifKeywords { get; set; }
    public string RulesNotifSendTime { get; set; }
    public string RulesNotifSendBy { get; set; }
    public string RulesAgreedBy { get; set; }
    public string RulesAgreedTime { get; set; }
}
