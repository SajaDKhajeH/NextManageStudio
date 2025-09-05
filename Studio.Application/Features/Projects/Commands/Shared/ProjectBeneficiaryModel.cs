using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectBeneficiaryModel
{
    public long? Id { get; set; }
    public decimal Expense { get; set; }
    public string Desc { get; set; }
    public ItemComboBoxDto Beneficiary { get; set; }
}
