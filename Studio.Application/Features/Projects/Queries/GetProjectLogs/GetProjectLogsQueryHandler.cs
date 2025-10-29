using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetProjectLogs;

public class GetProjectLogsQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetProjectLogsQuery, PaginatedResultDto<GetProjectLogsDto>>
{
    public async Task<PaginatedResultDto<GetProjectLogsDto>> Handle(GetProjectLogsQuery request, CancellationToken ct)
    {
        var projectLogsQuery = uow.ProjectLogs.Where(x => x.ProjectId == request.ProjectId);

        if (request.LogType != null)
        {
            projectLogsQuery = projectLogsQuery.Where(x => x.LogType == request.LogType);
        }

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            projectLogsQuery = projectLogsQuery.Where(x => x.Text.Contains(request.SearchText));
        }

        var totalCount = await projectLogsQuery.CountAsync(ct);

        var projectLogs = await projectLogsQuery
            .OrderByDescending(f => f.CreationTime)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .Join(uow.Users, l => l.CreatedById, u => u.Id, (l, u) => new { L = l, U = u })
            .Select(x => new GetProjectLogsDto
            (
                $"{x.U.FirstName} {x.U.LastName}",
                x.L.LogType.GetDisplayName(),
                x.L.Text,
                x.L.CreationTime.ToShamsiWithTime()
            )).ToListAsync(ct);

        return new PaginatedResultDto<GetProjectLogsDto>
        {
            Items = projectLogs,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}