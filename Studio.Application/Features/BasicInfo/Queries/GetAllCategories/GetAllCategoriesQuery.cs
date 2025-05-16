using Studio.Application.Dtos;

namespace Studio.Application.Features.BasicInfo.Queries.GetAllCategories;

public record GetAllCategoriesQuery : IRequest<List<ItemComboBoxDto<int>>>;
