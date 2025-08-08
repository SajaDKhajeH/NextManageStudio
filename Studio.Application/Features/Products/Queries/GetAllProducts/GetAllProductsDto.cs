namespace Studio.Application.Features.Products.Queries.GetAllProducts;

public class GetAllProductsDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string GroupTitle { get; set; }
    public decimal SalePrice { get; set; }
    
}
