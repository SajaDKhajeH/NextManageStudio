namespace Studio.Application.Features.Products.Queries.GetProducts;

public class ProductDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public decimal? SalePrice { get; set; }
    public decimal? BuyPrice { get; set; }
    public bool CheckInventory { get; set; }
    public int Inventory { get; set; }
    public bool Active { get; set; }
    public string GroupTitle { get; set; } // Optional for group name
}