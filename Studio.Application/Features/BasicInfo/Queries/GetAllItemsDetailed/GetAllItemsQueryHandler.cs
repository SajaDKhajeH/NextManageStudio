using Studio.Application.Features.BasicInfo.Queries.GetAllItemsDetailed;

namespace Studio.Application.Features.Items.Queries.GetAllItemsDetailed;

public class GetAllItemsDetailedHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllItemsDetailedQuery, List<GetAllItemsDetailedDto>>
{
    public async Task<List<GetAllItemsDetailedDto>> Handle(GetAllItemsDetailedQuery request, CancellationToken cancellationToken)
    {
        var items = await uow.Items
         .Where(x => x.Active && x.CategoryId == request.CategoryId)
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(x => new GetAllItemsDetailedDto
        {
            Id = x.Id,
            Title = x.Title,
            Color = x.Color
        }).ToListAsync(cancellationToken);

        return items;
    }
}