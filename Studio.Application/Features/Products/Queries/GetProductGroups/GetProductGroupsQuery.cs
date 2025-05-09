using Studio.Application.Dtos;

namespace Studio.Application.Features.Products.Queries.GetProducts;
public class GetProductGroupsQuery : IRequest<List<ItemComboBoxDto<int>>>;