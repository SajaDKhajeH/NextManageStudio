using Studio.Application.Dtos;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllSubItems;

public class GetAllSubItemsQuery : IRequest<List<ItemComboBoxDto>>
{
    public Guid Id { get; set; }
}
