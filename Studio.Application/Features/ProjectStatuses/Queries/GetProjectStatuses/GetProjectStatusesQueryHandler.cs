using Studio.Shared.Dtos;

namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatuses;

public class GetProjectStatusesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProjectStatusesQuery, PaginatedResultDto<GetProjectStatusesDto>>
{
    public async Task<PaginatedResultDto<GetProjectStatusesDto>> Handle(GetProjectStatusesQuery request, CancellationToken cancellationToken)
    {
        var query = uow.ProjectStatuses.AsNoTracking();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            query = query.Where(x => x.Title.Contains(request.SearchText));
        }

        var items = await query
        .OrderBy(x => x.Priority)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(i => new GetProjectStatusesDto
        {
            Id = i.Id,
            Title = i.Title,
            Active = i.Active,
            Priority = i.Priority
        }).ToListAsync(cancellationToken);

        var totalCount = await query.CountAsync(cancellationToken);

        return new PaginatedResultDto<GetProjectStatusesDto>()
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}
