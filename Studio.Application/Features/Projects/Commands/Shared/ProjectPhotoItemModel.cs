using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectPhotoItemModel
{
    public long? Id { get; set; }
    public ItemComboBoxDto Designer { get; set; }
    public int? Duration { get; set; }
    public int? SelectCount { get; set; }
    public int? ThemeCount { get; set; }
    public int? ShotCount { get; set; }
    public string DesignerDescription { get; set; }
    public string SheetUrl { get; set; }
    public string[] Codes { get; set; }
    public string DeliveryDate { get; set; }
}
