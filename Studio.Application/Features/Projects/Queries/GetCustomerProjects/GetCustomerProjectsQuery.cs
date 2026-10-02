using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Queries.GetCustomerProjects;

public record GetCustomerProjectsQuery : IRequest<Result<CustomerPanelViewModel>>;
