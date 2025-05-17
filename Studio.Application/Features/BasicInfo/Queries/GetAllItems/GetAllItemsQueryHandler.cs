using Studio.Application.Dtos;

namespace Studio.Application.Features.Items.Queries.GetAllItems;

public class GetAllItemsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllItemsQuery, List<ItemComboBoxDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<ItemComboBoxDto>> Handle(GetAllItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.Items
         .Where(x => x.Active && x.CategoryId == request.CategoryId)
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(i => new ItemComboBoxDto
        {
            Id = i.Id,
            Title = i.Title
        }).ToListAsync(cancellationToken);

        return items;
    }
}