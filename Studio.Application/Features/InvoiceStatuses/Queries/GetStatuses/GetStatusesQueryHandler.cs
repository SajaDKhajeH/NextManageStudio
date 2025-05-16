using Studio.Application.Features.BasicInfo.Queries.GetItems;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.InvoiceStatuses.Queries.GetStatuses;

public class GetStatusesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetStatusesQuery, PaginatedResultDto<GetStatusesDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<PaginatedResultDto<GetStatusesDto>> Handle(GetStatusesQuery request, CancellationToken cancellationToken)
    {
        var query = _uow.InvoiceStatuses.AsNoTracking();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            query = query.Where(x => x.Title.Contains(request.SearchText));
        }

        var items = await query
        .OrderByDescending(x => x.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(i => new GetStatusesDto
        {
            Id = i.Id,
            Title = i.Title,
            Active = i.Active,
            Priority = i.Priority,
            IsRemovable = i.IsRemovable
        }).ToListAsync(cancellationToken);

        var totalCount = await query.CountAsync(cancellationToken);

        return new PaginatedResultDto<GetStatusesDto>()
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}
