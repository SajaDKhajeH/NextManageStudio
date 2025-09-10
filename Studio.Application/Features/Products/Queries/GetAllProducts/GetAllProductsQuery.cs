namespace Studio.Application.Features.Products.Queries.GetAllProducts;

public class GetAllProductsQuery : IRequest<List<GetAllProductsDto>>
{
    public long GroupId { get; set; }
}
