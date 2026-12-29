using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectBeneficiaryModel
{
    public long? Id { get; set; }
    /// <summary>Null when the reader may not see fees (<see cref="ProjectFeeAccess"/>). Zero or null = not typed.</summary>
    public decimal? Fee { get; set; }
    /// <summary>«بدون دستمزد». Omitted = a client that does not know it: the stored choice stays unless a fee is sent.</summary>
    public bool? NoPay { get; set; }
    public ItemComboBoxDto Beneficiary { get; set; }
    public ItemComboBoxDto Role { get; set; }
}
