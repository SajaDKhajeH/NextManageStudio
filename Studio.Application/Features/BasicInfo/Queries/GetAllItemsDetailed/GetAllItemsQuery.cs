using Studio.Application.Features.BasicInfo.Queries.GetAllItemsDetailed;

namespace Studio.Application.Features.Items.Queries.GetAllItemsDetailed;

public class GetAllItemsDetailedQuery : IRequest<List<GetAllItemsDetailedDto>>
{
    public short CategoryId { get; set; }
}