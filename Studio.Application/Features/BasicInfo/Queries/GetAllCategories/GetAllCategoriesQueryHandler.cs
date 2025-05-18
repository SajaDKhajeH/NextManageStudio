using Studio.Application.Dtos;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllCategories;

public class GetAllCategoriesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllCategoriesQuery, List<CategoryDto>>
{
    private readonly IStudioUnitOfWork _uow = uow;
    public async Task<List<CategoryDto>> Handle(GetAllCategoriesQuery request, CancellationToken cancellationToken)
    {
        var items = await _uow.Categories
        .Select(i => new CategoryDto
        {
            Id = i.Id,
            Title = i.Title,
            IsSystemic = i.IsSystemic
        }).ToListAsync(cancellationToken);
        return items;
    }
}
