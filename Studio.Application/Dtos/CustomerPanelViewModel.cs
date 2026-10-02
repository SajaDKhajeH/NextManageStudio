using Studio.Application.Features.Projects.Queries.GetCustomerProjects;

namespace Studio.Application.Dtos;

public class CustomerPanelViewModel
{
    public decimal DebitPrice { get; set; }
    public List<GetCustomerProjectDto> Projects { get; set; }

}