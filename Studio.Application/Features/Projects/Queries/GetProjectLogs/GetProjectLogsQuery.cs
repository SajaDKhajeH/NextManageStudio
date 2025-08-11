using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Projects.Queries.GetProjectLogs;

public class GetProjectLogsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetProjectLogsDto>>
{
    public Guid ProjectId { get; set; }
}
