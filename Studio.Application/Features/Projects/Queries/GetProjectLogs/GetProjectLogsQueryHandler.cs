using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetProjectLogs;

public class GetProjectLogsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProjectLogsQuery, PaginatedResultDto<GetProjectLogsDto>>
{
    public async Task<PaginatedResultDto<GetProjectLogsDto>> Handle(GetProjectLogsQuery request, CancellationToken cancellationToken)
    {
        var projectLogsQuery = uow.ProjectLogs.Where(x => x.ProjectId == request.ProjectId);

        var totalCount = await projectLogsQuery.CountAsync();

        var projectLogs = await projectLogsQuery
        .OrderByDescending(f => f.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Join(uow.Users, l => l.CreatedById, u => u.Id, (l, u) => new { L = l, U = u })
        .Select(x => new GetProjectLogsDto
        {
            Creator = $"{x.U.FirstName} {x.U.LastName}",
            DateTime = x.L.CreationTime.ToShamsiWithTime(),
            Text = x.L.Text
        }).ToListAsync(cancellationToken);

        return new PaginatedResultDto<GetProjectLogsDto>
        {
            Items = projectLogs,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}
