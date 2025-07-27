using Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatuses;

namespace Studio.Application.Features.ProjectStatuses.Queries.GetAllProjectStatuses;

public record GetAllProjectStatusesQuery : IRequest<List<GetProjectStatusesDto>>;
