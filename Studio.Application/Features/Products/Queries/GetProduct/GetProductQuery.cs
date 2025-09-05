namespace Studio.Application.Features.Products.Queries.GetProduct
{
    public record GetProductQuery(long ProductId) : IRequest<Result<GetProductDto>>;
}