using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectTimeModel
{
    public long? Id { get; set; }
    /// <summary>Read-only: the appointment this time is persistently linked to. Ignored on create/update.</summary>
    public long? ScheduleId { get; set; }
    /// <summary>Read-only: true when <see cref="ScheduleId"/> is set. Ignored on create/update.</summary>
    public bool IsScheduleLinked { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    /// <summary>مدت زمان (دقیقه)</summary>
    public int? Duration { get; set; }
    public ItemComboBoxDto Location { get; set; }
    public ItemComboBoxDto Hall { get; set; }


    public bool StaffsActive { get; set; }
    /// <summary>
    /// تیم اجرایی (ذینفعان با نقش ثابت)
    /// </summary>
    public List<ProjectBeneficiaryModel> Team { get; set; }
    /// <summary>
    /// Write only: stored <see cref="Team"/> rows the user removed. When sent, every other stored row is kept even if
    /// <see cref="Team"/> lacks it (a deactivated person, a hidden column). Omitted = a client from before this field.
    /// </summary>
    public List<long> RemovedTeamIds { get; set; }
    /// <summary>Execution responsibilities. On write: omitted = keep, empty = clear the unlocked ones.</summary>
    public List<Features.Execution.ExecutionAssignmentDto> ExecutionAssignments { get; set; }
    public bool EquipmentsActive { get; set; }
    public List<ProjectEquipmentModel> Equipments { get; set; }
    public bool PhotosActive { get; set; }
    public List<ProjectPhotoItemModel> Photos { get; set; }
    public bool VideosActive { get; set; }
    public List<ProjectVideoItemModel> Videos { get; set; }

    public bool AlbumActive { get; set; }
    public List<ProjectAlbumItemModel> Albums { get; set; }
}
