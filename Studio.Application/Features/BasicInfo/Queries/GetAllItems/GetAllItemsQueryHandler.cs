using Studio.Application.Dtos;

namespace Studio.Application.Features.Items.Queries.GetAllItems;

public class GetAllItemsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllItemsQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await uow.Items
         .Where(x => x.Active && x.CategoryId == request.CategoryId)
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(x => new ItemComboBoxDto
        {
            Id = x.Id,
            Title = x.Title
        }).ToListAsync(cancellationToken);

        return items;
    }
}