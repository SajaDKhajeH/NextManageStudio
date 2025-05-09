namespace Studio.Application.Features.Products.Commands.CreateProduct
{
    public record CreateProductCommand(
    string Title,
    bool Active,
    decimal? SalePrice,
    decimal? BuyPrice,
    int? InventoryCount,
    int GroupId,
    string Desc,
    int? Priority,
    bool CheckInventory
    ) : IRequest<Result<Guid>>;
}