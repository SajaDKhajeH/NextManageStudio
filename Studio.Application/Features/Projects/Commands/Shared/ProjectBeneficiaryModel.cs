using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectBeneficiaryModel
{
    public long? Id { get; set; }
    public decimal Fee { get; set; }
    public ItemComboBoxDto Beneficiary { get; set; }
    public ItemComboBoxDto Role { get; set; }
}
