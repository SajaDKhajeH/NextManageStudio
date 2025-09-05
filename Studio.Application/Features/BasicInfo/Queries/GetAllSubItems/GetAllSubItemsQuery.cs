using Studio.Application.Dtos;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllSubItems;

public class GetAllSubItemsQuery : IRequest<List<GetAllSubItemsDto>>
{
    public long Id { get; set; }
}
