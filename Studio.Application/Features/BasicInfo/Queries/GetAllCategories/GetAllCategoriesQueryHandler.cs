using Studio.Domain.Enums;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllCategories;

public class GetAllCategoriesQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllCategoriesQuery, List<CategoryDto>>
{
    public async Task<List<CategoryDto>> Handle(GetAllCategoriesQuery request, CancellationToken cancellationToken)
    {
        var noCat = (short)Categories.NoCategory;

        var items = await uow.Categories
        .Where(x => x.Id != noCat)
        .Select(i => new CategoryDto
        {
            Id = i.Id,
            Title = i.Title,
            IsSystemic = i.IsSystemic
        }).ToListAsync(cancellationToken);
        return items;
    }
}
