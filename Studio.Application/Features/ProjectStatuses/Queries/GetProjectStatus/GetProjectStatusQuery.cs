using Studio.Application.Features.Products.Queries.GetProduct;

namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatus;

public record GetProjectStatusQuery(Guid Id) : IRequest<Result<GetProjectStatusDto>>;
