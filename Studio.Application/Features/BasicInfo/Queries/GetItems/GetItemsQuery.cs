using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.BasicInfo.Queries.GetItems;

public class GetItemsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<ItemDto>>
{
    public short Category { get; set; } 
}
