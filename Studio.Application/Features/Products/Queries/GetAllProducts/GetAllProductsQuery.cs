namespace Studio.Application.Features.Products.Queries.GetAllProducts;

public class GetAllProductsQuery : IRequest<List<GetAllProductsDto>>
{
    public int GroupId { get; set; }
}
