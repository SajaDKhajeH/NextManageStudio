using Studio.Application.Dtos;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectTimeModel
{
    public long? Id { get; set; }
    public string Date { get; set; }
    public string Time { get; set; }
    public decimal RentalCost { get; set; }
    public ItemComboBoxDto Location { get; set; }
    public ItemComboBoxDto Hall { get; set; }


    public bool StaffsActive { get; set; }
    /// <summary>
    /// تیم اجرایی (ذینفعان با نقش ثابت)
    /// </summary>
    public List<ProjectBeneficiaryModel> Team { get; set; }
    public bool EquipmentsActive { get; set; }
    public List<ProjectEquipmentModel> Equipments { get; set; }
    public bool PhotosActive { get; set; }
    public List<ProjectPhotoItemModel> Photos { get; set; }
    public bool VideosActive { get; set; }
    public List<ProjectVideoItemModel> Videos { get; set; }

    public bool AlbumActive { get; set; }
    public List<ProjectAlbumItemModel> Albums { get; set; }
}
