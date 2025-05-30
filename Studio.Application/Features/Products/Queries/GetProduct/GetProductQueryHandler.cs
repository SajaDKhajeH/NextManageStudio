using Studio.Application.Features.Products.Queries.GetProduct;

namespace Studio.Application.Features.Products.Queries;

public class GetProductQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetProductQuery, Result<GetProductDto>>
{
    public async Task<Result<GetProductDto>> Handle(GetProductQuery request, CancellationToken cancellationToken)
    {
        var product = await uow.Products
        .Include(p => p.Group)
        .FirstOrDefaultAsync(x => x.Id == request.ProductId, cancellationToken);

        if (product == null)
        {
            return Result<GetProductDto>.Failed("Product with ID {request.ProductId} not found.");
        }

        var p = new GetProductDto
        {
            Id = product.Id,
            Title = product.Title,
            Active = product.Active,
            SalePrice = product.SalePrice ?? 0,
            BuyPrice = product.BuyPriceInitialInventory ?? 0,
            Inventory = product.InitialInventoryCount ?? 0,
            GroupId = product.GroupId,
            GroupTitle = product.Group.Title,
            Desc = product.Description,
            CheckInventory = product.CheckInventory,
            Priority = product.Priority ?? 0
        };
        return Result<GetProductDto>.Ok(p); 
    }
}