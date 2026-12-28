using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectAlbumItemModel
{
    public long? Id { get; set; }
    public ItemComboBoxDto Designer { get; set; }
    public ItemComboBoxDto Size { get; set; }
    public ItemComboBoxDto Type { get; set; }
    public int? SheetCount { get; set; }
    public int? ExtraSheetCount { get; set; }
    public string DesignerDescription { get; set; }
    public string DeliveryDate { get; set; }
    public bool HasValue { get; internal set; }
}

