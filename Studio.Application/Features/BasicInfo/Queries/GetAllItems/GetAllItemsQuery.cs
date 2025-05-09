using Studio.Application.Dtos;

namespace Studio.Application.Features.Items.Queries.GetAllItems;

public class GetAllItemsQuery : IRequest<List<ItemComboBoxDto>>
{
    public short CategoryId { get; set; }
}