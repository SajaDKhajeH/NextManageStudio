using Studio.Application.Dtos;

namespace Studio.Application.Features.Families.Queries.GetAllFamilies;

public class GetAllFamiliesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetAllFamiliesQuery, List<ItemComboBoxDto>>
{
    public async Task<List<ItemComboBoxDto>> Handle(GetAllFamiliesQuery request, CancellationToken cancellationToken = default)
    {
        var families = await uow.ViewFamilies
            .Where(x => x.Active)
            .Select(x => new ItemComboBoxDto
            {
                Id = x.Id,
                Title = $"{x.Title}-{x.FatherMobile ?? ""}-{x.MotherMobile ?? ""}"
            }).ToListAsync(cancellationToken);
        return families;
    }
}
