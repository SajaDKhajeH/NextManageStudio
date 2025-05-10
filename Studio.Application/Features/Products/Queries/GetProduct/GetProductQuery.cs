namespace Studio.Application.Features.Products.Queries.GetProduct
{
    public record GetProductQuery(Guid ProductId) : IRequest<Result<GetProductDto>>;
}