using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectVideoItemModel
{
    public long? Id { get; set; }
    public string Title { get; set; }
    public int VideoDuration { get; set; }
    public int VideoLength { get; set; }
    public ItemComboBoxDto Editor { get; set; }
    public ItemComboBoxDto ClipType { get; set; }
    public string Description { get; set; }
    public string DeliveryDate { get; set; }
}
