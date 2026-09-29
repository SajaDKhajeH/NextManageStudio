using Studio.Application.Dtos;
using Studio.Application.Features.Projects.Commands.Shared;

namespace Studio.Application.Features.Projects.Queries.GetProject;

public class GetProjectVM
{
    internal Domain.Enums.ProjectStatuses StepKey { get; init; }
    public bool ShowDesignerSteps { get; set; }
    public bool ShowAlbumDesignerSteps { get; set; }
    public bool ShowEditorSteps { get; set; }
    public long? DesignerStepId { get; set; }
    public long? EditorStepId { get; set; }
    public long? AlbumDesignerStepId { get; set; }
    public long? ProjectStatusId { get; set; }
    //public long? StatusIdForChangeWorkerStep { get; set; }
    //public long? StatusIdForChangeAlbumStep { get; set; }
    public string ProjectTitle { get; set; }
    public string ProjectCode { get; set; }
    public long ProjectTypeId { get; set; }
    public List<long> ProjectTypeIds { get; set; }
    public long? ScheduleId { get; set; }
    public string Description { get; set; }
    public long FamilyId { get; set; }
    public bool IsForce { get; set; }
    public long? DesignerId { get; set; }
    public long? AlbumDesignerId { get; set; }
    public long? AlbumSizeId { get; set; }
    public long? AlbumTypeId { get; set; }
    public int? AlbumPageCount { get; set; }
    public int? AlbumExtraPageCount { get; set; }
    public string PhotoBaseDir { get; set; }
    public int? PhotographyDuration { get; set; }
    public int? PhotoSelectCount { get; set; }
    public int? PhotoThemeCount { get; set; }
    public int? PhotoShotCount { get; set; }
    public long? EditorId { get; set; }
    public string VideoBaseDir { get; set; }
    public bool HasContract { get; set; }
    //public List<ProjectCheckListDto> CheckList { get; set; }
    public List<ProjectTimeModel> ProjectTimes { get; set; }
    public bool HasRule { get; set; }
    public string RulesNotifText { get; set; }
    public string RulesNotifKeywords { get; set; }
    public string RulesNotifSendTime { get; set; }
    public string RulesNotifSendBy { get; set; }
    public string RulesAgreedBy { get; set; }
    public string RulesAgreedTime { get; set; }
    public List<long> TagIds { get; set; }
    public string LastScheduleDate { get; set; }
    public string LastScheduleTime { get; set; }
    public string LastPayDateTime { get; set; }
    public decimal LastPayAmount { get; set; }
    public decimal CustomerDebitBalance { get; set; }
}