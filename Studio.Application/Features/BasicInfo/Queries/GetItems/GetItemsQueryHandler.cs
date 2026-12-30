using Studio.Application.Features.BasicInfo.Queries.GetItems;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Shared.Dtos;

namespace Studio.Application.Features.Items.Queries.GetItems;

public class GetItemsQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetItemsQuery, PaginatedResultDto<ItemDto>>
{
    public async Task<PaginatedResultDto<ItemDto>> Handle(GetItemsQuery request, CancellationToken cancellationToken)
    {
        var query = uow.Items.AsNoTracking().Where(x => x.CategoryId == request.Category);

        if (!string.IsNullOrEmpty(request.SearchText))
        {
            query = query.Where(x => x.Title.Contains(request.SearchText));
        }

        var items = await query
        .OrderBy(x => x.Priority)
        .ThenByDescending(x => x.CreationTime)
        .Skip(request.PageIndex * request.PageSize)
        .Take(request.PageSize)
        .Select(x => new ItemDto
        {
            Id = x.Id,
            NotificationTemplateId = x.NotificationTemplateId,
            PreStepNotificationTemplateId = x.PreStepNotificationTemplateId,
            Title = x.Title,
            Active = x.Active,
            Priority = x.Priority,
            Color = x.Color,
            NotificationActive = x.NotificationTemplate == null ? false : x.NotificationTemplate.Active
        }).ToListAsync(cancellationToken);

        if (StepSmsRules.StepCategories.Contains(request.Category))
        {
            // Not from the page itself: it may be filtered or start further on.
            var firstStepId = await uow.Items.Where(x => x.CategoryId == request.Category && x.Active)
                .OrderBy(x => x.Priority).ThenBy(x => x.Id).Select(x => x.Id).FirstOrDefaultAsync(cancellationToken);
            foreach (var item in items)
                item.IsFirstStep = item.Id == firstStepId;
        }

        var totalCount = await query.CountAsync(cancellationToken);

        return new PaginatedResultDto<ItemDto>()
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}