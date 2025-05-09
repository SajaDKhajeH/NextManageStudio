using Studio.Application.Features.BasicInfo.Queries.GetAllItems;

namespace Studio.Application.Features.Items.Queries.GetAllItems;

public class GetAllItemsQuery : IRequest<List<ItemComboBoxDto>>
{
    public short CategoryId { get; set; }
}