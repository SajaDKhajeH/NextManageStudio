namespace Studio.Application.Features.BasicInfo.Queries.GetAllSubItems;

public class GetAllSubItemsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllSubItemsQuery, List<GetAllSubItemsDto>>
{
    public async Task<List<GetAllSubItemsDto>> Handle(GetAllSubItemsQuery request, CancellationToken cancellationToken)
    {
        var item = await uow.Items.Include(x => x.SubItems)
         .Where(x => x.Id == request.Id)
         .SingleOrDefaultAsync(cancellationToken);

        if (item == null)
            return new List<GetAllSubItemsDto>();

        var items = item.SubItems
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(i => new GetAllSubItemsDto
        {
            Id = i.Id,
            Title = i.Title,
            Priority = i.Priority,
            Active = i.Active
        }).ToList();

        return items;
    }
}
