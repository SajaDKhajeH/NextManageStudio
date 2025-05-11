using Studio.Application.Dtos;

namespace Studio.Application.Features.Families.Queries.GetAllFamilies
{
    public record GetAllFamiliesQuery : IRequest<List<ItemComboBoxDto>>;
}
