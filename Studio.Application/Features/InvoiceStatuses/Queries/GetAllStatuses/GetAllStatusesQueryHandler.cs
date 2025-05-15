using Studio.Application.Dtos;

namespace Studio.Application.Features.InvoiceStatuses.Queries.GetAllStatuses;

public class GetAllStatusesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllStatusesQuery, List<ItemComboBoxDto<int>>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<ItemComboBoxDto<int>>> Handle(GetAllStatusesQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.InvoiceStatuses
            .OrderBy(x => x.Priority) 
            .Select(i => new ItemComboBoxDto<int>
            {
                Id = i.Id,
                Title = i.Name
            }).ToListAsync(cancellationToken);

        return items;
    }
}
