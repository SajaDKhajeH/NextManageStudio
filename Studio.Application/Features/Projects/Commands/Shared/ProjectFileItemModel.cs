using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectFileItemModel
{
    public Guid? Id { get; set; }
    public string Code { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Worker { get; set; }
}
