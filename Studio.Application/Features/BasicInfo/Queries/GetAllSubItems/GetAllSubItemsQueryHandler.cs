using Studio.Application.Dtos;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllSubItems;

public class GetAllSubItemsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSubItemsQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllSubItemsQuery request, CancellationToken cancellationToken)
    {
        var item = await uow.Items.Include(x => x.SubItems)
         .Where(x => x.Id == request.Id)
         .SingleOrDefaultAsync(cancellationToken);

        if (item == null)
            return new List<ItemComboBoxDto>();

        var items = item.SubItems
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(i => new ItemComboBoxDto
        {
            Id = i.Id,
            Title = i.Title,
            Priority = i.Priority
        }).ToList();

        return items;
    }
}
