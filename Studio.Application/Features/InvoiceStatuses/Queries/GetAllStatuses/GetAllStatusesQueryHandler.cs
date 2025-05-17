namespace Studio.Application.Features.InvoiceStatuses.Queries.GetAllStatuses;

public class GetAllStatusesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllStatusesQuery, List<InvoiceStatusDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<InvoiceStatusDto>> Handle(GetAllStatusesQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.InvoiceStatuses
            .Where(x => x.Active)
            .OrderBy(x => x.Priority)
            .Select(i => new InvoiceStatusDto
            {
                Id = i.Id,
                Title = i.Title,
                IsRemovable = i.IsRemovable,
                Priority = i.Priority,
                Active = i.Active
            }).ToListAsync(cancellationToken);

        return items;
    }
}
