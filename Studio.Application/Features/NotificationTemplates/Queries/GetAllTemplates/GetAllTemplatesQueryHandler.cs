namespace Studio.Application.Features.NotificationTemplates.Queries.GetAllTemplates;

public class GetAllTemplatesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllTemplatesQuery, List<TemplateDto>>
{
    public async Task<List<TemplateDto>> Handle(GetAllTemplatesQuery request, CancellationToken cancellationToken)
    {
        var items = await uow.NotificationTemplates
            .Where(x => x.Active)
            .OrderBy(x => x.Priority)
            .Select(i => new TemplateDto
            {
            }).ToListAsync(cancellationToken);

        return items;
    }
}
