using Studio.Application.Features.Products.Commands.Shared;

namespace Studio.Application.Features.Products.Commands.CreateProduct;

public class CreateProductCommand : IProductUpsert, IRequest<Result<long>>
{
    public string Title { get; set; }
    public bool Active { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal? BuyPrice { get; set; }
    public int? InventoryCount { get; set; }
    public int GroupId { get; set; }
    public string Desc { get; set; }
    public int Priority { get; set; }
    public bool CheckInventory { get; set; }
}