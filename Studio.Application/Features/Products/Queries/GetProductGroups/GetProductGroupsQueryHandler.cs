using Studio.Application.Dtos;
using Studio.Application.Features.Products.Queries.GetProducts;

namespace Studio.Application.Features.Products.Queries;

public class GetProductGroupsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProductGroupsQuery, List<ItemComboBoxDto<int>>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<List<ItemComboBoxDto<int>>> Handle(GetProductGroupsQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.ProductGroups
            .Select(g => new ItemComboBoxDto<int>
            {
                Id = g.Id,
                Title = g.Title
            }).ToListAsync(cancellationToken);

        return items;
    }
}