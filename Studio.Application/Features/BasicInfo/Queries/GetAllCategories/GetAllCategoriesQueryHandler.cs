using Studio.Application.Dtos;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllCategories;

public class GetAllCategoriesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllCategoriesQuery, List<ItemComboBoxDto<int>>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<ItemComboBoxDto<int>>> Handle(GetAllCategoriesQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.Categories
        .Select(i => new ItemComboBoxDto<int>
        {
            Id = i.Id,
            Title = i.Title
        }).ToListAsync(cancellationToken);
        return items;
    }
}
