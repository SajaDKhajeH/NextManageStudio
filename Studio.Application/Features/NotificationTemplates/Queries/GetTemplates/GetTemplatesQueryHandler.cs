using Studio.Shared.Dtos;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;

public class GetTemplatesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetTemplatesQuery, PaginatedResultDto<GetTemplatesDto>>
{
    public async Task<PaginatedResultDto<GetTemplatesDto>> Handle(GetTemplatesQuery request, CancellationToken cancellationToken)
    {
        var query = uow.NotificationTemplates.AsNoTracking();

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            query = query.Where(x => x.Title.Contains(request.SearchText));
        }

        var items = await query
        .OrderBy(x => x.Priority)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(i => new GetTemplatesDto
        {
            Id = i.Id,
            Title = i.Title,
            KeyWords = i.Keywords,
            SendToFather = i.SendToFather,
            SendToMother = i.SendToMother,
            TemplateText = i.TemplateText,
            Active = i.Active
        }).ToListAsync(cancellationToken);

        var totalCount = await query.CountAsync(cancellationToken);

        return new PaginatedResultDto<GetTemplatesDto>()
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}

