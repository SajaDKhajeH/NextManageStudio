namespace Studio.Application.Features.Products.Queries.GetProduct;

public class GetProductDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public decimal SalePrice { get; set; }
    public int Priority { get; set; }
    public decimal BuyPrice { get; set; }
    public int Inventory { get; set; }
    public long GroupId { get; set; }
    public string GroupTitle { get; set; } 
    public string Desc { get; set; }
    public bool CheckInventory { get; set; }
}