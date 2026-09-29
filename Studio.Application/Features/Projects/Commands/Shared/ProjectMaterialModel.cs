using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectEquipmentModel
{
    public long? Id { get; set; }
    public decimal Cost { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Equipment { get; set; }
}
