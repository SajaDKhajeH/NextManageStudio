using Studio.Application.Features.BasicInfo.Queries.GetAllItemsDetailed;

namespace Studio.Application.Features.Items.Queries.GetAllItemsDetailed;

public class GetAllItemsDetailedHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllItemsDetailedQuery, List<GetAllItemsDetailedDto>>
{
    public async Task<List<GetAllItemsDetailedDto>> Handle(GetAllItemsDetailedQuery request, CancellationToken ct)
    {
        var items = await uow.Items
         .Where(x => x.Active && x.CategoryId == request.CategoryId)
         .OrderBy(x => x.Priority)
         .ThenByDescending(x => x.CreationTime)
        .Select(x => new GetAllItemsDetailedDto
        {
            Id = x.Id,
            Title = x.Title,
            Color = x.Color,
            Priority = x.Priority,
            ParentId = x.ParentId,
            ParentTitle = x.Parent != null ? x.Parent.Title : null,
            DefaultProjectTypeId = x.DefaultProjectTypeId,
            DefaultProjectTypeTitle = x.DefaultProjectType != null ? x.DefaultProjectType.Title : null
        }).ToListAsync(ct);

        return items;
    }
}