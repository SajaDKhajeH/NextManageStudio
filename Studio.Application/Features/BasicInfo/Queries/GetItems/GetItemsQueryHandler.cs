using Studio.Application.Features.BasicInfo.Queries.GetItems;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Items.Queries.GetItems;

public class GetItemsQueryHandler(IStudioUnitOfWork unitOfWork) : IRequestHandler<GetItemsQuery, PaginatedResultDto<ItemDto>>
{
    private readonly IStudioUnitOfWork _uow = unitOfWork;
    public async Task<PaginatedResultDto<ItemDto>> Handle(GetItemsQuery request, CancellationToken cancellationToken)
    {
        var query = _uow.Items.AsNoTracking();

        // قابلیت جستجو بر اساس `Title`
        if (!string.IsNullOrEmpty(request.SearchText))
        {
            query = query.Where(i => EF.Functions.Like(i.Title, $"%{request.SearchText}%"));
        }

        // فیلتر بر اساس Active بودن
        if (request.Active.HasValue)
        {
            query = query.Where(i => i.Active == request.Active.Value);
        }

        // صفحه‌بندی
        var items = await query
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(i => new ItemDto
        {
            Id = i.Id,
            Title = i.Title,
            CategoryId = i.CategoryId,
            Active = i.Active,
            Priority = i.Priority
        })
        .ToListAsync(cancellationToken);

        var totalCount = await query.CountAsync(cancellationToken);


        return new PaginatedResultDto<ItemDto>()
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}