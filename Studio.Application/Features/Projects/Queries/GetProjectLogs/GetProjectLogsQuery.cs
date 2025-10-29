using Studio.Domain.Enums;
using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Projects.Queries.GetProjectLogs;

public sealed class GetProjectLogsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetProjectLogsDto>>
{
    public long ProjectId { get; set; }
    public LogTypes? LogType { get; set; }
}
