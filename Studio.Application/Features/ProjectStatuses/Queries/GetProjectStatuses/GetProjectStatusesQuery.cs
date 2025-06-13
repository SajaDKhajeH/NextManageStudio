using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatuses;

public class GetProjectStatusesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetProjectStatusesDto>>;
