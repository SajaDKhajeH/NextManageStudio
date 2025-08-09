using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectMaterialModel
{
    public Guid? Id { get; set; }
    public decimal Expense { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Material { get; set; }
}
