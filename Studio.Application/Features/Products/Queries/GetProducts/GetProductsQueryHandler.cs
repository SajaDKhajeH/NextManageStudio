using Studio.Application.Features.Products.Queries.GetProducts;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Products.Queries;

public class GetProductsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProductsQuery, PaginatedResultDto<ProductDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;

    public async Task<PaginatedResultDto<ProductDto>> Handle(GetProductsQuery request, CancellationToken cancellationToken)
    {
        var productsQuery = _uow.Products.AsQueryable();
        if (request.GroupId > 0)
        {
            productsQuery = productsQuery.Where(x => x.GroupId == request.GroupId);
        }
        if (!string.IsNullOrEmpty(request.SearchText))
        {
            productsQuery = productsQuery.Where(f =>
            f.Title.Contains(request.SearchText));
        }
        var totalCount = await productsQuery.CountAsync();
        var products = await productsQuery
        .OrderByDescending(f => f.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Include(p => p.Group)
        .Select(p => new ProductDto
        {
            Id = p.Id,
            Title = p.Title,
            SalePrice = p.SalePrice,
            BuyPrice = p.BuyPriceInitialInventory,
            CheckInventory = p.CheckInventory,
            Inventory = p.InitialInventoryCount ?? 0,
            Active = p.Active,
            GroupTitle = p.Group.Title
        })
        .ToListAsync(cancellationToken);
        return new PaginatedResultDto<ProductDto>
        {
            Items = products,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}