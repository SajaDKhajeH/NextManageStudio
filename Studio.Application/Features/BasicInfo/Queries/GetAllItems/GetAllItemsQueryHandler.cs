using Studio.Application.Features.BasicInfo.Queries.GetAllItems;

namespace Studio.Application.Features.Items.Queries.GetAllItems;

public class GetAllItemsQueryHandler(IStudioUnitOfWork unitOfWork) : IRequestHandler<GetAllItemsQuery, List<ItemComboBoxDto>>
{
    private readonly IStudioUnitOfWork _uow = unitOfWork;
    public async Task<List<ItemComboBoxDto>> Handle(GetAllItemsQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.Items
         .Where(x => x.CategoryId == request.CategoryId)
        .AsNoTracking()
        .Select(i => new ItemComboBoxDto
        {
            Id = i.Id,
            Title = i.Title
        })
        .ToListAsync(cancellationToken);

        return items;
    }
}