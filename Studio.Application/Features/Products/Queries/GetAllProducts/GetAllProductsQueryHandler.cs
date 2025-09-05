namespace Studio.Application.Features.Products.Queries.GetAllProducts;

public class GetAllProductsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllProductsQuery, List<GetAllProductsDto>>
{
    public async Task<List<GetAllProductsDto>> Handle(GetAllProductsQuery request, CancellationToken cancellationToken)
    {
        var products = await uow.Products
             .Where(x => x.GroupId == request.GroupId && x.Active)
             .OrderBy(x => x.Priority)
             .Select(x => new GetAllProductsDto
             {
                 Id = x.Id,
                 Title = x.Title,
                 GroupTitle = x.Group.Title,
                 SalePrice = x.SalePrice ?? 0
             }).ToListAsync(cancellationToken);

        return products;
    }
}
