using Studio.Application.Dtos;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;

public class GetAllTemplatesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetAllTemplatesQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllTemplatesQuery request, CancellationToken ct)
    {
        var items = await uow.NotificationTemplates
            .Where(x => x.Active)
            //.Where(x => x.ProjectTypeId == null)
            .Where(x => request.Keys == null || request.Keys.Contains(x.Key))
            .OrderBy(x => x.Priority)
            .Select(x => new ItemComboBoxDto
            {
                Id = x.Id,
                Title = x.Title
            }).ToListAsync(ct);

        return items;
    }
}