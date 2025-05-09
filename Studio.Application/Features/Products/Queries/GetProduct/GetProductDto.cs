namespace Studio.Application.Features.Products.Queries.GetProduct;

public class GetProductDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public decimal SalePrice { get; set; }
    public int Priority { get; set; }
    public decimal BuyPrice { get; set; }
    public int Inventory { get; set; }
    public int GroupId { get; set; }
    public string GroupTitle { get; set; } // To include the title of the product group
    public string Desc { get; set; }
    public bool CheckInventory { get; set; }
}