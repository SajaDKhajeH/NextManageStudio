using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Products.Queries.GetProducts
{
    public class GetProductsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<ProductDto>>
    {
        public int GroupId { get; set; }
    }
}